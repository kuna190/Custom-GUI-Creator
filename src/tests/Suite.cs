using System;
using System.IO;
using System.IO.Compression;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Drawing;
using System.Linq;
using System.Windows.Controls.Primitives;
using Kadr;

class Suite {
    static void Check(bool state,string why) {if(!state)throw new Exception(why);}
    static void Press(ButtonBase b){b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));}
    static void Capture(string name,Window win) {
        FrameworkElement grid=(FrameworkElement)win.Content;
        int w=(int)win.Width-16,h=(int)win.Height-40;
        if(h<=0)h=600;
        grid.Measure(new System.Windows.Size(w,h));
        grid.Arrange(new Rect(0,0,w,h));grid.UpdateLayout();
        var img=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        img.Render(grid);
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(img));
        using(var file=File.Create(name+".png")) png.Save(file);
    }
    static void TestPack(Clip clip,string name,Settings s) {
        string file=Path.GetFullPath(name+".zip");
        var plan=new Plan(clip,s);
        var mod=Pack.Export(file,clip,s,i=>{},CancellationToken.None);
        Check((mod!=null)==plan.Motion,"mod logic");
        if(mod!=null) {
            using(var z=ZipFile.OpenRead(mod)) Check(z.GetEntry("pl/kadr/mixin/InventoryMixin.class")!=null,"missing mixin");
        }
        using(var z=ZipFile.OpenRead(file)) {
            using(var data=z.GetEntry(Pack.Inventory).Open())
            using(var bg=new Bitmap(data)) {
                Check(bg.Width==256*s.Scale && bg.Height==256*s.Scale && bg.GetPixel(0,0).A==0 && bg.GetPixel(210*s.Scale,20*s.Scale).A==0,"static layout");
                Check(bg.GetPixel(107*s.Scale,101*s.Scale).A==255,"center");
                if(plan.Motion) {
                    using(var input=z.GetEntry("assets/kadr/inventory.bin").Open())
                    using(var output=File.Create(name+".bin")) input.CopyTo(output);
                    for(int i=0;i<plan.Pages;i++) {
                        using(var page=z.GetEntry("assets/kadr/textures/kadr/page_"+i+".png").Open())
                        using(var atlas=new Bitmap(page)){
                            Check(atlas.Width==176*s.Scale*plan.Columns && atlas.Height==166*s.Scale*plan.PageRows(i),"atlas dimensions");
                            Check(atlas.Width<=2048 && atlas.Height<=2048,"atlas limit");
                            if(i==0)Check(atlas.GetPixel(48*s.Scale,38*s.Scale)==bg.GetPixel(48*s.Scale,38*s.Scale),"fallback");
                            for(int n=0;n<plan.Capacity && i*plan.Capacity+n<plan.Count;n++){
                                using(var expected=Render.Make(clip.At(plan.FrameTime(i*plan.Capacity+n)),s,s.Scale)) {
                                    for(int x=5;x<176;x+=25) for(int y=4;y<166;y+=23)
                                        Check(expected.GetPixel(x*s.Scale,y*s.Scale).ToArgb()==atlas.GetPixel((176*(n%plan.Columns)+x)*s.Scale,(166*(n/plan.Columns)+y)*s.Scale).ToArgb(),"mapping");
                                }
                            }
                        }
                    }
                }
            }
        }
        Console.WriteLine("OK "+name+" "+plan.Count+" frames, "+plan.Duration+"ms, "+plan.Pages+" sheets");
    }
    static void CheckWindows(){
        var pages=GuiLayout.All.Select(x=>new GuiPage(x){Media=Path.GetFullPath("proba.gif")}).ToArray();
        GuiPage Get(string id)=>pages.Single(x=>x.Layout.Id==id);
        string Build(string name)=>Pack.ExportMany(name+".zip",pages,p=>{},CancellationToken.None);
        Check(pages.Length==34,"34 GUI");
        var chest=Get("chest_3");
        var craft=Get("crafting_table");
        chest.Enabled=true;chest.Options.Start=200;chest.Options.End=1550;chest.Options.Speed=.75;chest.Options.TitleBg=false;chest.Options.Zoom=1.6;
        craft.Options.Scale=4;craft.Media=Path.GetFullPath("missing-disabled.mp4");
        Check(Build("only-27")!=null,"chest needs new mod");
        using(var z=ZipFile.OpenRead("only-27.zip")){
            Check(z.GetEntry("assets/kadr/gui/chest_3.bin")!=null,"chest selected");
            Check(!z.Entries.Any(e=>e.FullName.Contains("crafting") || e.FullName.Contains("inventory") || e.FullName.Contains("chest_6") || e.FullName.Contains("generic_54")),"no other GUI");
        }
        var original=File.ReadAllBytes("only-27.zip");
        craft.Enabled=true;
        try{Build("only-27");throw new Exception("missing enabled file accepted");}catch(InvalidDataException){}
        Check(original.SequenceEqual(File.ReadAllBytes("only-27.zip")),"atomic archive");
        craft.Media=Path.GetFullPath("proba.png");
        Get("chest_6").Enabled=true;Get("chest_6").Options.Still=true;
        Get("chest_6").Position=600;
        Project.Write("saved.kadr",pages,1,GameTarget.Find("1.21.4"));
        var loaded=Project.Read("saved.kadr",out int number,out var game);
        Check(game.Game=="1.21.4","project version");
        var xml=File.ReadAllText("saved.kadr");
        File.WriteAllText("prior.kadr",xml.Replace("format=\"13\"","format=\"12\"").Replace(" game=\"1.21.4\"",""));
        Project.Read("prior.kadr",out _,out var previousTarget);
        Check(previousTarget==GameTarget.Default,"1.2 project migration");
        File.WriteAllText("unknown.kadr",xml.Replace("game=\"1.21.4\"","game=\"unknown\""));
        try{Project.Read("unknown.kadr",out _,out _);throw new Exception("unknown game accepted");}catch(InvalidDataException){}
        Check(number==1 && loaded[1].Options.Start==200 && loaded[1].Options.Speed==.75 && !loaded[1].Options.TitleBg && loaded[1].Options.Zoom==1.6 &&
              loaded[3].Options.Scale==4 && loaded[3].Media==craft.Media && loaded.Count(x=>x.Enabled)==3,"project settings");
        pages=loaded;
        Build("multi");
        using(var z=ZipFile.OpenRead("multi.zip")){
            Check(z.GetEntry(Get("crafting_table").Layout.Texture)!=null&&z.GetEntry("assets/kadr/gui/crafting_table.bin")==null,"photo without timeline");
            Check(z.GetEntry("assets/kadr/gui/chest_3.bin")!=null&&z.GetEntry("assets/kadr/gui/chest_6.bin")!=null,"two sizes");
        }
        foreach(var page in pages)page.Enabled=false;
        try{Build("empty");throw new Exception("empty selection");}catch(InvalidOperationException){}
        pages[0].Enabled=true;pages[0].Options.KeepCraft=true;
        Build("keep");
        using(var z=ZipFile.OpenRead("keep.zip"))Check(z.GetEntry(Pack.Inventory)==null && z.GetEntry("assets/kadr/gui/inventory_keep.bin")!=null,"keep actual 2x2");
        using(var z=ZipFile.OpenRead("keep.zip"))
        using(var input=z.GetEntry("assets/kadr/textures/kadr/inventory_keep/page_0.png").Open())
        using(var bitmap=new Bitmap(input))
            Check(bitmap.GetPixel(224,74).A==0 && bitmap.GetPixel(178,74).A==255,"preserved crafting alpha");
        foreach(var page in pages){
            page.Enabled=true;page.Media=Path.GetFullPath("proba.gif");
            page.Options=new Settings{Gui=page.Layout,Start=100,End=430,Fps=10,Scale=1};
        }
        Build("every");
        using(var z=ZipFile.OpenRead("every.zip"))foreach(var page in pages){
            var l=page.Layout;
            var id=l.Id=="inventory"?"":l.Id+"/";
            using(var f=z.GetEntry("assets/kadr/textures/kadr/"+id+"page_0.png").Open())
            using(var b=new Bitmap(f)){
                Check(b.Width==2*l.Width && b.Height==2*l.Height,"atlas "+l.Id);
            }
            if(l.ChestRows==0)using(var f=z.GetEntry(l.Texture).Open())using(var b=new Bitmap(f)){
                Check(b.Width==l.CanvasW && b.Height==l.CanvasH,"canvas "+l.Id);
            }
        }
        foreach(var page in pages)page.Enabled=false;
        chest=Get("chest_3");chest.Enabled=true;chest.Media="";
        chest.Options=new Settings{Gui=chest.Layout,Scale=2,Fps=15,Shade=48};
        Build("Custom-GUI-Chest-27");
        Console.WriteLine("OK 34 GUI / project round trip / mixed settings / disabled controls / preserved 2x2 / only chest 9x3");
    }
    static void CheckTargets(){
        Check(GameTarget.All.Length==10 && GameTarget.All.Select(t=>t.Game).Distinct().Count()==10,"game versions");
        foreach(var game in GameTarget.All){
            var dir=Directory.CreateDirectory("targets/"+game.Game).FullName;
            var pages=GuiLayout.All.Select(x=>new GuiPage(x){Enabled=game.Supports(x),Media=Path.GetFullPath("proba.gif"),
                Options=new Settings{Gui=x,Scale=1,Start=100,End=300,Fps=10}}).ToArray();
            string Write(string name)=>Pack.ExportMany(Path.Combine(dir,name+".zip"),pages,n=>{},CancellationToken.None,game);
            string mod=Write("every");
            Check(Path.GetFileName(mod)==game.ModName && File.ReadAllBytes(mod).SequenceEqual(File.ReadAllBytes("../build/"+game.ModName)),"embedded mod "+game);
            using(var z=ZipFile.OpenRead(mod))
            using(var meta=new StreamReader(z.GetEntry("fabric.mod.json").Open())){
                Check(meta.ReadToEnd().Contains("\"minecraft\": \""+game.Game+"\""),"wrong mod metadata");
            }
            using(var z=ZipFile.OpenRead(Path.Combine(dir,"every.zip"))){
                using(var data=new StreamReader(z.GetEntry("pack.mcmeta").Open())){
                    var meta=data.ReadToEnd();
                    Check(meta.Contains(game.Game) && meta.Contains(game.Format.ToString()),"pack format");
                }
                Check(z.Entries.Count(e=>e.FullName.EndsWith(".bin"))==pages.Count(p=>p.Enabled),"layout count");
                if(game.Game=="1.20.1"){
                    Check(!z.Entries.Any(e=>e.FullName.Contains("crafter")||e.FullName.EndsWith("/furnace.png")||e.FullName.EndsWith("/inventory.png")),"preserve secondary sprites");
                    pages.Single(p=>p.Layout.Id=="crafter").Enabled=true;
                    try{Write("bad");throw new Exception("crafter accepted");}catch(InvalidDataException){}
                }
            }
            foreach(var p in pages)p.Enabled=p.Layout.Id=="chest_3";
            Check(Write("only-27")==mod,"single chest");
            foreach(var p in pages)p.Enabled=p.Layout.Id=="inventory";
            pages[0].Options.KeepCraft=true;
            Check(Write("keep")==mod,"inventory keep");
            pages[0].Options.KeepCraft=false;pages[0].Options.Still=true;
            Check((Write("still")!=null)==(game.Game=="1.20.1"),"still mod requirement");
            Console.WriteLine("OK "+game+" format "+game.Format+", mod, all layouts, single chest, keep original, still");
        }
    }
    [STAThread] static int Main() {
        try {
            Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.GetCultureInfo("en-US");
            var app=new Application();
            var editor=new Studio();var main=editor.Window;
            Check(((TextBlock)main.FindName("GuiTitle")).Text=="Inventory","English inventory");
            Capture("main",main);
            var list=(StackPanel)main.FindName("GuiRows");
            var toggles=list.Children.OfType<Border>().Select(b=>(CheckBox)((DockPanel)b.Child).Children[0]).ToArray();
            Check(!((Button)main.FindName("Export")).IsEnabled,"empty UI");
            toggles[1].IsChecked=true; Press(toggles[1]);
            Check(((TextBlock)main.FindName("GuiTitle")).Text.Contains("27") && ((Button)main.FindName("Export")).IsEnabled,"chest selected");
            ((Slider)main.FindName("Zoom")).Value=135;
            Check(((TextBlock)main.FindName("GuiTitle")).Text=="Chest · 27 slots","English chest");
            Capture("chest",main);
            toggles[2].IsChecked=true;Press(toggles[2]);
            Check(((Slider)main.FindName("Zoom")).Value==100,"separate GUI zoom");
            Capture("double",main);
            Press((Button)((DockPanel)toggles[1].Parent).Children[1]);
            Check(((Slider)main.FindName("Zoom")).Value==135,"restored zoom");
            Press((Button)main.FindName("GuiNone"));
            Check(((TextBlock)main.FindName("GuiCount")).Text=="0 / 34","none");
            Press((Button)((DockPanel)toggles[0].Parent).Children[1]);
            var help=App.WindowFrom("help.xaml");help.Height=665;
            Capture("help",help);
            var zoom=(Slider)main.FindName("Zoom");
            zoom.Value=180;
            Check(((TextBlock)main.FindName("ZoomLabel")).Text=="180%","zoom");
            ((Button)main.FindName("Reset")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(zoom.Value==100,"reset");
            var group=(UniformGrid)main.FindName("CraftGroup");
            Press((Button)group.Children[1]);
            Check(group.Children.Count==2 && ((CheckBox)main.FindName("TitleBg")).Visibility!=Visibility.Visible,"keep 2x2 mode");
            Capture("original",main);
            Press((Button)main.FindName("Cut"));
            ((Slider)main.FindName("SourceSeek")).Value=1350;
            Press((Button)main.FindName("InHere"));
            ((Slider)main.FindName("SourceSeek")).Value=3400;
            Press((Button)main.FindName("OutHere"));
            Check(((TextBox)main.FindName("CutFrom")).Text.Replace(',','.')=="1.35","mark in");
            Check(((TextBox)main.FindName("CutTo")).Text.Replace(',','.')=="3.4","mark out");
            ((TextBox)main.FindName("CutFrom")).Text="3,9";
            Check(!((Button)main.FindName("CutOK")).IsEnabled,"bad cut range");
            ((TextBox)main.FindName("CutFrom")).Text="1,35";
            Check(((Button)main.FindName("CutOK")).IsEnabled,"fixed cut range");
            ((TextBox)main.FindName("CutFrom")).Text="1.35";
            Check(((Button)main.FindName("CutOK")).IsEnabled,"English decimal input");
            Capture("trim",main);
            main.Width=852;main.Height=575;Capture("smallTrim",main);
            Press((Button)main.FindName("CutCancel"));
            Check(((Slider)main.FindName("Seek")).Maximum==3999,"cancelled selection");
            Capture("compact",main);
            Press((Button)main.FindName("GuiMenu"));
            Capture("narrow",main);
            Press((Button)main.FindName("GuiMenu"));
            Press((Button)group.Children[0]);
            main.Width=940;main.Height=660;Capture("small",main);main.Close();
            CheckWindows();
            CheckTargets();
            using(var src=new Bitmap(150,90)) {
                src.SetResolution(300,300);
                src.SetPixel(149,89,System.Drawing.Color.Magenta);
                using(var fit=Clip.Fit(src,1))
                    Check(fit.GetPixel(149,89).ToArgb()==System.Drawing.Color.Magenta.ToArgb(),"image DPI");
            }
            foreach(var pair in new[]{Tuple.Create("proba.gif",630),Tuple.Create("dlugi.mp4",12100),Tuple.Create("dlugi.mp4",13999)}) {
                using(var p=Clip.Open(pair.Item1,pair.Item2,n=>{},CancellationToken.None,true))
                using(var m=Clip.Open(pair.Item1,pair.Item2,n=>{},CancellationToken.None)) {
                    Check(p.Frames.Count==1,"scrub decodes single frame");
                    var a=p.At(0);var b=m.At(0);
                    for(int y=0;y<a.Height;y+=6)for(int x=0;x<a.Width;x+=8)
                        Check(a.GetPixel(x,y).ToArgb()==b.GetPixel(x,y).ToArgb(),"trim preview vs export "+pair);
                    Console.WriteLine("OK trim preview vs export "+pair);
                }
            }
            using(var clip=Clip.Open("proba.jpg",0,n=>{},CancellationToken.None)) {
                TestPack(clip,"foto",new Settings{Mode=1,Theme=3,Scale=4});
            }
            using(var clip=Clip.Open("proba.gif",0,n=>{},CancellationToken.None)) {
                TestPack(clip,"gif",new Settings{Scale=2,Fps=20,Speed=.5});
                TestPack(clip,"stop",new Settings{Scale=2,Still=true,Start=600});
                TestPack(clip,"fast",new Settings{Scale=1,Start=500,End=1500,Speed=2.0,Pixel=true,Mode=2});
                var flag=new CancellationToken(true);
                try { Pack.Export("abort.zip",clip,new Settings(),n=>{},flag);throw new Exception("cancellation"); }
                catch(OperationCanceledException) {Check(!File.Exists("abort.zip"),"cancel created file");}
            }
            using(var clip=Clip.Open("proba.mp4",0,n=>{},CancellationToken.None)) {
                TestPack(clip,"film",new Settings{Scale=3,Start=100,End=2400,Speed=1.5,Zoom=1.4,X=.1,Y=-.08,Shade=20});
            }
            using(var clip=Demo.Create()) TestPack(clip,"Custom-GUI-Night",new Settings());
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
