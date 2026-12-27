using System;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using Drawing=System.Drawing;
using Imaging=System.Drawing.Imaging;

namespace Kadr {
    internal sealed partial class Studio {
        public Window Window {get;}
        T Get<T>(string id) where T:FrameworkElement => (T)Window.FindName(id);
        Button Btn(string id)=>Get<Button>(id);
        Slider Slide(string id)=>Get<Slider>(id);
        CheckBox Check(string id)=>Get<CheckBox>(id);
        TextBlock Text(string id)=>Get<TextBlock>(id);
        TextBox Box(string id)=>Get<TextBox>(id);
        static SolidColorBrush Brush(string hex)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        readonly Dictionary<string,List<Button>> groups=new Dictionary<string,List<Button>>();
        readonly List<Button> colors=new List<Button>();
        readonly Image view;
        readonly Stopwatch clock=new Stopwatch();
        readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
        readonly int[] rates={5,10,15,20,30};
        Settings settings=new Settings();
        Clip clip;
        Plan plan;
        WriteableBitmap buffer;
        Point anchor;
        double dragX,dragY,position;
        bool playing,hold,dragging,syncing,closing;
        int previous=-1;
        CancellationTokenSource job;
        bool Busy=>job!=null;
        static string Seconds(double ms)=>(ms/1000).ToString("0.###");
        static string Time(double ms)=>(ms/1000).ToString("0.00")+" s";
        static double Clamp(double x,double min,double max)=>Math.Max(min,Math.Min(max,x));
        public Studio() {
            Window=App.WindowFrom("studio.xaml");
            Window.Width=Math.Min(Window.Width,SystemParameters.WorkArea.Width-18);
            Window.Height=Math.Min(Window.Height,SystemParameters.WorkArea.Height-20);
            Get<Image>("Mark").Source=Window.Icon;
            view=Get<Image>("CanvasImage");
            AddGroup("CraftGroup",new[]{"Custom","Keep original"},i=>settings.KeepCraft=i==1);
            SetupTrim();
            AddGroup("FitGroup",new[]{"Fill","Fit","Stretch"},i=>{settings.Mode=i;settings.X=settings.Y=0;});
            AddGroup("FpsGroup",Array.ConvertAll(rates,v=>v.ToString()),i=>settings.Fps=rates[i]);
            AddGroup("ScaleGroup",new[]{"1×","2×","3×","4×"},i=>settings.Scale=i+1);
            var sw=Get<StackPanel>("Swatches");
            var tips=new[]{"Violet","Mint","White","Pink","Gold"};
            for(int i=0;i<5;i++){
                var c=Render.Accent(i);
                var b=new Button{Width=25,Height=25,Margin=new Thickness(5,0,0,0),Padding=new Thickness(0),ToolTip=tips[i],BorderThickness=new Thickness(2),Background=new SolidColorBrush(Color.FromRgb(c.R,c.G,c.B)),Foreground=Brush("#19182B")};
                int k=i; b.Click+=(o,e)=>{settings.Theme=k;Update();};
                colors.Add(b);sw.Children.Add(b);
            }
            Btn("Open").Click+=(o,e)=>OpenFile();
            Btn("Export").Click+=async(o,e)=>await Export();
            Btn("Trim").Click+=async(o,e)=>await ApplyTrim();
            Btn("Cancel").Click+=(o,e)=>job?.Cancel();
            Btn("Reset").Click+=(o,e)=>Reset();
            Btn("Center").Click+=(o,e)=>{settings.X=settings.Y=0;Draw(true);};
            Btn("Play").Click+=(o,e)=>Toggle();
            Btn("Help").Click+=(o,e)=>Help();
            foreach(string name in new[]{"Zoom","Shade","Dim","Speed"}) Slide(name).ValueChanged+=(o,e)=>{if(!syncing) Update();};
            Check("TitleBg").Click+=(o,e)=>Update();
            Check("Pixel").Click+=(o,e)=>Update();
            Check("Avatar").Click+=(o,e)=>Draw(true);
            Check("Still").Click+=(o,e)=>{
                if(Check("Still").IsChecked==true) playing=false;
                Update();
            };
            Slide("Seek").ValueChanged+=(o,e)=>{
                if(syncing || Busy || plan==null) return;
                position=Slide("Seek").Value;
                clock.Restart();Draw(false);
            };
            Slide("Seek").PreviewMouseLeftButtonDown+=(o,e)=>{hold=true;};
            Slide("Seek").PreviewMouseLeftButtonUp+=(o,e)=>{hold=false;clock.Restart();};
            Slide("Seek").LostMouseCapture+=(o,e)=>{hold=false;clock.Restart();};
            Window.PreviewDragOver+=(o,e)=>{e.Effects=!Busy&&!cutting&&e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
            Window.PreviewDrop+=(o,e)=>{
                if(!Busy && !cutting && e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length>0) Import(files[0]);
                e.Handled=true;
            };
            view.MouseLeftButtonDown+=(o,e)=>{
                if(e.ClickCount==2){settings.X=settings.Y=0;Draw(true);return;}
                dragging=true;anchor=e.GetPosition(view);dragX=settings.X;dragY=settings.Y;view.CaptureMouse();
            };
            view.MouseMove+=(o,e)=>{
                if(!dragging || e.LeftButton!=MouseButtonState.Pressed) return;
                var point=e.GetPosition(view);
                settings.X=Clamp(dragX+(point.X-anchor.X)/view.ActualWidth,-3.5,3.5);
                settings.Y=Clamp(dragY+(point.Y-anchor.Y)/view.ActualHeight,-3.5,3.5);
                Draw(true);
            };
            view.MouseLeftButtonUp+=(o,e)=>{dragging=false;view.ReleaseMouseCapture();};
            view.LostMouseCapture+=(o,e)=>dragging=false;
            view.MouseWheel+=(o,e)=>{Slide("Zoom").Value=Clamp(Slide("Zoom").Value+Math.Sign(e.Delta)*5,20,400);e.Handled=true;};
            Window.PreviewKeyDown+=async(o,e)=>{
                if(Busy) { if(e.Key==Key.Escape) job?.Cancel(); return; }
                if(cutting) {CutKey(e);return;}
                if(gamePicker.IsDropDownOpen || (gamePicker.IsKeyboardFocusWithin && e.Key==Key.Space))return;
                if(e.Key==Key.Escape && menuOpen){menuOpen=false;LayoutMenu();e.Handled=true;return;}
                if(Keyboard.FocusedElement==Box("GuiSearch") && (e.Key==Key.Space || e.Key==Key.Enter))return;
                bool typing=Keyboard.FocusedElement is TextBox;
                if(e.Key==Key.Space && !typing) {e.Handled=true;Toggle();}
                else if(e.Key==Key.T && Keyboard.Modifiers==ModifierKeys.Control) {e.Handled=true;BeginCut();}
                else if(e.Key==Key.O && Keyboard.Modifiers==ModifierKeys.Control) {e.Handled=true;OpenFile();}
                else if(e.Key==Key.S && Keyboard.Modifiers==ModifierKeys.Control) {e.Handled=true;await Export();}
                else if(e.Key==Key.F1) {e.Handled=true;Help();}
                else if(e.Key==Key.Enter && typing) {e.Handled=true;await ApplyTrim();}
            };
            Window.Closing+=(o,e)=>{
                if(Busy) {e.Cancel=true;closing=true;job.Cancel();}
                else {timer.Stop();CancelFrame();clip?.Dispose();}
            };
            timer.Interval=TimeSpan.FromMilliseconds(16);
            timer.Tick+=(o,e)=>{
                double elapsed=clock.Elapsed.TotalMilliseconds;clock.Restart();
                if(!playing || hold || Busy || cutting || !plan.Motion || settings.Still || Window.WindowState==WindowState.Minimized) return;
                position=(position+elapsed)%plan.Duration;
                Draw(false);
            };
            clip=Demo.Create();
            SetupWorkspace();Reset();RefreshList();clock.Start();timer.Start();
        }
        void AddGroup(string name,string[] items,Action<int> change) {
            var list=new List<Button>();groups[name]=list;
            var grid=Get<UniformGrid>(name);
            for(int i=0;i<items.Length;i++){
                var b=new Button{Content=items[i],Height=30,Padding=new Thickness(0),FontSize=12,Margin=new Thickness(1.5,0,1.5,0)};
                int k=i;
                b.Click+=(o,e)=>{change(k);Update();};
                list.Add(b);grid.Children.Add(b);
            }
        }
        void Select(string name,int current) {
            int i=0;
            foreach(var b in groups[name]){
                bool active=i++==current;
                if(b.Tag is bool old && active==old) continue;
                b.Tag=active;
                b.Background=Brush(active?"#40365E":"#252735");
                b.Foreground=Brush(active?"#E2DAFF":"#B4B8CF");
                b.BorderBrush=Brush(active?"#9276EC":"#343748");
            }
        }
        void Reset() {
            settings=new Settings{Gui=Active.Layout,End=clip.Length,KeepCraft=activeGui==0 && settings.KeepCraft};
            syncing=true;
            Slide("Zoom").Value=100;Slide("Shade").Value=settings.Shade;Slide("Dim").Value=settings.Dim;Slide("Speed").Value=100;
            Check("Pixel").IsChecked=Check("Still").IsChecked=false;
            Check("Avatar").IsChecked=true;Check("TitleBg").IsChecked=true;
            syncing=false;
            SetRange(0,clip.Length);
        }
        void SetRange(int start,int end) {
            settings.Start=start;settings.End=end;position=0;
            Box("From").Text=Seconds(clip.Offset+start);Box("To").Text=Seconds(clip.Offset+end);
            playing=clip.Motion && Check("Still").IsChecked!=true;
            clock.Restart();Update();
        }
        void Update() {
            if(clip==null || syncing) return;
            double fraction=plan==null?0:position/plan.Duration;
            settings.Zoom=Slide("Zoom").Value/100;
            settings.Shade=(int)Slide("Shade").Value;
            settings.Dim=(int)Slide("Dim").Value;
            settings.Speed=Slide("Speed").Value/100;
            settings.Pixel=Check("Pixel").IsChecked==true;
            settings.Still=Check("Still").IsChecked==true;
            Get<DockPanel>("InventoryTools").Visibility=activeGui==0?Visibility.Visible:Visibility.Collapsed;
            Select("CraftGroup",settings.KeepCraft?1:0);
            var hint=Text("Gesture");
            hint.Text=!target.Supports(Active.Layout)?"Crafter is unavailable in this version. Your edits are saved.":settings.KeepCraft?"The original 2 × 2 crafting area requires the client mod.":Active.Layout.Hint;
            hint.ToolTip=hint.Text;
            settings.TitleBg=Check("TitleBg").IsChecked==true;
            Check("TitleBg").Visibility=(activeGui==0?!settings.KeepCraft:settings.Gui.Labels.Count>0)?Visibility.Visible:Visibility.Collapsed;
            var live=settings.Copy();live.Still=false;
            plan=new Plan(clip,live);
            position=Math.Min(plan.Duration-1,Math.Max(0,fraction*plan.Duration));
            Select("FitGroup",settings.Mode);Select("FpsGroup",Array.IndexOf(rates,settings.Fps));Select("ScaleGroup",settings.Scale-1);
            for(int i=0;i<colors.Count;i++) {
                colors[i].BorderBrush=Brush(settings.Theme==i?"#FFFFFF":"#1B1D29");
                colors[i].Content=settings.Theme==i?"✓":"";
            }
            foreach(string n in new[]{"Zoom","Shade","Dim"}) Text(n+"Label").Text=Slide(n).Value.ToString("0")+"%";
            Text("SpeedLabel").Text=settings.Speed.ToString("0.00")+"×";
            Text("Dims").Text=(settings.Scale*settings.Gui.Width)+" × "+(settings.Scale*settings.Gui.Height)+" px";
            view.Width=settings.Gui.Width*3;view.Height=settings.Gui.Height*3;
            Text("FileName").Text=clip.Name;
            Text("FileName").ToolTip=clip.IsDemo?"Built-in example":clip.File;
            Text("FileInfo").Text=clip.IsDemo?"Example   •   Drop a GIF, video or image here":Path.GetExtension(clip.File).TrimStart('.').ToUpperInvariant()+"   •   "+clip.Width+" × "+clip.Height+(clip.Motion?"   •   "+Time(clip.Total):"");
            bool active=clip.Motion && !settings.Still;
            Check("Still").IsEnabled=clip.Motion;
            Get<StackPanel>("MotionTools").IsEnabled=active;
            Get<StackPanel>("MotionTools").Opacity=active?1:.46;
            Get<Grid>("TrimBar").Visibility=clip.Motion || clip.Total>clip.Length || clip.Offset>0 ? Visibility.Visible : Visibility.Collapsed;
            Btn("Cut").Visibility=Get<Grid>("TrimBar").Visibility;
            Text("TrimHint").Text=clip.Motion||clip.Total>clip.Length||clip.Offset>0?"Start and end in seconds   •   Up to 12 s":"Still image";
            string requirement="ZIP + Fabric mod for "+target.Game;
            Text("Summary").Text=!target.Supports(Active.Layout)?"Excluded from Minecraft "+target.Game+"\nSelect 1.20.4 or newer for this layout."
                :active ? plan.Count+" frames   •   "+plan.ActualFps.ToString("0.#")+" FPS   •   ~"+plan.TextureMb.ToString("0.#")+" MB in game\n"+(plan.Limited?"FPS reduced to fit the texture memory limit.":requirement)
                : (target.Routed(settings)?requirement:"Static ZIP   •   No mod required")+(clip.Motion?"\nUse the slider to pick a frame.":"");
            Text("Summary").Foreground=Brush(active&&plan.Limited?"#F2C08F":"#B7BBD4");
            Btn("Play").IsEnabled=active;
            syncing=true;
            Slide("Seek").IsEnabled=clip.Motion;Slide("Seek").Maximum=plan.Duration-1;
            syncing=false;
            Draw(true);
        }
        void Toggle() {
            if(!clip.Motion || settings.Still || Busy) return;
            playing=!playing;clock.Restart();Draw(false);
        }
        void Draw(bool force) {
            if(clip==null || plan==null || Busy) return;
            int index=plan.FrameAt(position);
            Btn("Play").Content=playing&&clip.Motion?"Ⅱ":"▶";
            syncing=true;Slide("Seek").Value=position;syncing=false;
            Text("Timer").Text=clip.Motion?(position/1000).ToString("0.00")+" / "+Time(plan.Duration):"Image";
            if(previous==index && !force) return;
            previous=index;
            int factor=settings.Scale;
            using(var bmp=Render.Make(clip.At(plan.FrameTime(index)),settings,factor,false,Check("Avatar").IsChecked==true)) {
                if(buffer==null || buffer.PixelWidth!=bmp.Width || buffer.PixelHeight!=bmp.Height) {
                    buffer=new WriteableBitmap(bmp.Width,bmp.Height,96,96,PixelFormats.Pbgra32,null);
                    view.Source=buffer;
                }
                RenderOptions.SetBitmapScalingMode(view,settings.Pixel?BitmapScalingMode.NearestNeighbor:BitmapScalingMode.Linear);
                var data=bmp.LockBits(new Drawing.Rectangle(0,0,bmp.Width,bmp.Height),Imaging.ImageLockMode.ReadOnly,Imaging.PixelFormat.Format32bppPArgb);
                try {buffer.WritePixels(new Int32Rect(0,0,bmp.Width,bmp.Height),data.Scan0,data.Stride*bmp.Height,data.Stride);}
                finally {bmp.UnlockBits(data);}
            }
        }
        void OpenFile() {
            if(Busy) return;
            var d=new OpenFileDialog{Title="Choose a GUI background",CheckFileExists=true,Filter="Supported media|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.mp4;*.m4v;*.wmv;*.avi;*.mkv;*.webm;*.mov|GIFs and images|*.gif;*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff|Videos|*.mp4;*.m4v;*.avi;*.wmv;*.mkv;*.webm;*.mov"};
            if(d.ShowDialog(Window)==true) Import(d.FileName);
        }
        void Error(string message)=>MessageBox.Show(Window,message,"Custom GUI Creator",MessageBoxButton.OK,MessageBoxImage.Warning);
        async Task<bool> Run(string title,Action<Action<int>,CancellationToken> action,bool media=false) {
            if(Busy) return false;
            job=new CancellationTokenSource();
            var token=job.Token;
            var progress=Get<ProgressBar>("Progress");
            progress.Value=0;Text("BusyText").Text=title;
            Get<Border>("Busy").Visibility=Visibility.Visible;Get<Grid>("Work").IsEnabled=false;
            int old=-1;
            var reporter=new Progress<int>(v=>{if(Busy && token==job.Token) progress.Value=v;});
            Action<int> report=v=>{if(v!=old){old=v;((IProgress<int>)reporter).Report(v);}};
            try {
                await Task.Run(()=>action(report,token));
                return !closing;
            } catch(OperationCanceledException) {return false;}
            catch(Exception e) {
                if(!closing) Error(media?"Could not read the file. Try a GIF, PNG, JPG or H.264 MP4.\n\n"+e.GetBaseException().Message:"Could not save the files.\n\n"+e.GetBaseException().Message);
                return false;
            } finally {
                Get<Border>("Busy").Visibility=Visibility.Collapsed;Get<Grid>("Work").IsEnabled=true;
                job.Dispose();job=null;clock.Restart();
                if(closing) _ = Window.Dispatcher.BeginInvoke(new Action(()=>Window.Close()));
            }
        }
        public async void Import(string path) {
            if(Busy || cutting) return;
            if(path.EndsWith(".kadr",StringComparison.OrdinalIgnoreCase)){await OpenProject(path);return;}
            Clip next=null;
            if(!await Run("Loading media…",(progress,token)=>next=Clip.Open(path,0,progress,token),true)) {next?.Dispose();return;}
            clip.Dispose();clip=next;Reset();RefreshList();
        }
        bool Milliseconds(string field,out int ms) {
            ms=0;
            if(!double.TryParse(Box(field).Text.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out double seconds) || seconds<0 || seconds>2000000) return false;
            ms=(int)Math.Round(seconds*1000);return true;
        }
        async Task<bool> ApplyTrim() {
            if(Busy) return false;
            if(Get<Grid>("TrimBar").Visibility==Visibility.Collapsed) return true;
            if(!Milliseconds("From",out int start)||!Milliseconds("To",out int end)||end<=start||end>clip.Total||end-start>Clip.Limit) {
                Error("Enter start and end times in seconds between 0 and "+Seconds(clip.Total)+". Select up to 12 seconds.");return false;
            }
            if(start==clip.Offset+settings.Start && end==clip.Offset+settings.End) return true;
            if(start<clip.Offset || end>clip.Offset+clip.Length) {
                Clip next=null;
                if(!await Run("Loading clip…",(progress,token)=>next=Clip.Open(clip.File,start,progress,token),true)) {next?.Dispose();return false;}
                clip.Dispose();clip=next;
            }
            SetRange(start-clip.Offset,Math.Min(end-clip.Offset,clip.Length));return true;
        }
        void Help(string zip=null,string mod=null) {
            StorePage();var dialog=App.WindowFrom("help.xaml");dialog.Owner=Window;
            var result=(TextBlock)dialog.FindName("Result");
            result.Text="Minecraft "+target+"   •   "+result.Text;
            var modVersion=(TextBlock)dialog.FindName("ModVersion");
            modVersion.Text=target.Game=="1.20.1"?"Use Fabric 1.20.1. Some still images also need the mod to preserve buttons and progress bars.":modVersion.Text+" Use Fabric "+target.Game+".";
            if(zip!=null) {
                ((TextBlock)dialog.FindName("Heading")).Text="Your pack is ready";
                result.Text=Path.GetFileName(zip)+"   •   "+(new FileInfo(zip).Length/1048576.0).ToString("0.##")+" MB   •   "+target+(mod==null?"\nNo mod required.":"\nIn the same folder    "+Path.GetFileName(mod));
                ((StackPanel)dialog.FindName("ModHelp")).Visibility=mod==null?Visibility.Collapsed:Visibility.Visible;
                var show=(Button)dialog.FindName("ShowDir");
                show.Visibility=Visibility.Visible;
                show.Click+=(o,e)=>{
                    try {Process.Start(new ProcessStartInfo(Path.GetDirectoryName(zip)){UseShellExecute=true});}
                    catch(Exception ex){MessageBox.Show(dialog,ex.Message,"Custom GUI Creator");}
                };
            }
            ((Button)dialog.FindName("SaveJar")).Click+=(o,e)=>{
                var d=new SaveFileDialog{Title="Save the Fabric mod for "+target.Game+" to your mods folder",Filter="Fabric mod|*.jar",DefaultExt=".jar",FileName=target.ModName,OverwritePrompt=true};
                if(d.ShowDialog(dialog)!=true) return;
                try {
                    if(!d.FileName.EndsWith(".jar",StringComparison.OrdinalIgnoreCase)) throw new IOException("Save the mod as a .jar file.");
                    Pack.WriteMod(d.FileName,target,true); MessageBox.Show(dialog,"Mod saved. Restart Minecraft with Fabric "+target.Game+".","Custom GUI Creator");
                } catch(Exception ex) {MessageBox.Show(dialog,ex.Message,"Custom GUI Creator");}
            };
            bool resume=playing;playing=false;
            dialog.ShowDialog();playing=resume;clock.Restart();
        }
    }
}
