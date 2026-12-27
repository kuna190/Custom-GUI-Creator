using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Threading.Tasks;
using System.Windows.Media;
using Microsoft.Win32;

namespace Kadr {
    internal sealed partial class Studio {
        GuiPage[] pages=GuiLayout.All.Select(x=>new GuiPage(x)).ToArray();
        GameTarget target=GameTarget.Default;
        ComboBox gamePicker=>Get<ComboBox>("Game");
        bool Included(GuiPage page)=>page.Enabled && target.Supports(page.Layout);
        int activeGui;
        GuiPage Active=>pages[activeGui];
        bool compact,menuOpen;
        readonly List<Border> guiRows=new List<Border>();
        readonly List<CheckBox> guiChecks=new List<CheckBox>();
        readonly List<TextBlock> guiLabels=new List<TextBlock>();
        readonly Dictionary<string,TextBlock> headers=new Dictionary<string,TextBlock>();
        TextBlock emptyList;
        void SetupWorkspace() {
            gamePicker.ItemsSource=GameTarget.All;
            gamePicker.SelectedItem=target;
            gamePicker.SelectionChanged+=(o,e)=>{
                if(!(gamePicker.SelectedItem is GameTarget chosen) || chosen==target)return;
                target=chosen;
                RefreshList();Update();
            };
            var stack=Get<StackPanel>("GuiRows");
            for(int i=0;i<pages.Length;++i){
                int num=i;
                var layout=pages[i].Layout;
                if(!headers.ContainsKey(layout.Group)) {
                    var head=new TextBlock{Text=layout.Group.ToUpperInvariant(),FontSize=10.5,FontWeight=FontWeights.SemiBold,Foreground=Brush("#A6A9C0"),Margin=new Thickness(7,12,0,6)};
                    headers.Add(layout.Group,head);stack.Children.Add(head);
                }
                var border=new Border{CornerRadius=new CornerRadius(7),BorderThickness=new Thickness(1),Margin=new Thickness(0,0,2,2),Padding=new Thickness(7,1,1,1)};
                var row=new DockPanel();
                var enable=new CheckBox{Width=24,VerticalAlignment=VerticalAlignment.Center,ToolTip="Include in ZIP · "+layout.Title};
                System.Windows.Automation.AutomationProperties.SetName(enable,"Export "+layout.Title);
                var title=new TextBlock{Text=layout.Title,FontSize=12.5,TextTrimming=TextTrimming.CharacterEllipsis,Width=152};
                var button=new Button{Content=title,Height=30,Padding=new Thickness(0),Background=Brush("#00000000"),BorderThickness=new Thickness(0),ToolTip=layout.Title+"\n"+layout.Hint};
                button.Click+=async(o,e)=>await GoTo(num);
                enable.Click+=async(o,e)=>{
                    bool value=enable.IsChecked==true;
                    if(value && activeGui!=num && !await GoTo(num)){enable.IsChecked=false;return;}
                    pages[num].Enabled=value;
                    RefreshList();
                };
                row.Children.Add(enable);row.Children.Add(button);border.Child=row;stack.Children.Add(border);
                guiRows.Add(border);guiChecks.Add(enable);guiLabels.Add(title);
            }
            emptyList=new TextBlock{FontSize=13,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(9,12,7,5),Foreground=Brush("#BFBDD4")};
            stack.Children.Add(emptyList);
            Check("Include").Click+=(o,e)=>{Active.Enabled=Check("Include").IsChecked==true;RefreshList();};
            Btn("GuiNone").Click+=(o,e)=>{foreach(var page in pages)page.Enabled=false; Check("GuiFilter").IsChecked=false;RefreshList();};
            Box("GuiSearch").TextChanged+=(o,e)=>{RefreshList();Get<ScrollViewer>("GuiScroll").ScrollToTop();};
            Btn("GuiClearSearch").Click+=(o,e)=>Box("GuiSearch").Clear();
            Check("GuiFilter").Click+=(o,e)=>RefreshList();
            Btn("GuiMenu").Click+=(o,e)=>{menuOpen=!menuOpen;LayoutMenu();};
            Btn("SaveProject").Click+=async(o,e)=>await SaveProject();
            Btn("OpenProject").Click+=async(o,e)=>await OpenProject(null);
            Get<Grid>("Work").SizeChanged+=(o,e)=>LayoutMenu();
            LayoutMenu();
        }
        void LayoutMenu() {
            double width=Get<Grid>("Work").ActualWidth;if(width<=0)width=Window.Width-16;
            compact=width<1080;
            if(!compact)menuOpen=false;
            ((ColumnDefinition)Window.FindName("GuiCol")).Width=new GridLength(compact?0:248);
            Get<Border>("GuiBar").Visibility=!compact || menuOpen?Visibility.Visible:Visibility.Collapsed;
            Btn("GuiMenu").Visibility=compact?Visibility.Visible:Visibility.Collapsed;
            Btn("GuiMenu").Content=menuOpen?"Close list":"Layouts";
            bool narrow=width<1030;
            Text("Product").FontSize=narrow?15:21;
            Text("Product").Text=narrow?"Custom GUI":"Custom GUI Creator";
            Btn("OpenProject").Content=narrow?"Open":"Open project";
            Btn("SaveProject").Content=narrow?"Save":"Save project";
            Btn("Help").Content=narrow?"Install":"Installation";
            Text("Brand").Visibility=compact?Visibility.Collapsed:Visibility.Visible;
            Text("GameLabel").Visibility=width<1120?Visibility.Collapsed:Visibility.Visible;
            Get<Image>("Mark").Visibility=width<900?Visibility.Collapsed:Visibility.Visible;
        }
        void RefreshList() {
            if(guiRows.Count==0)return;
            string term=Box("GuiSearch").Text.Trim();
            bool enabledOnly=Check("GuiFilter").IsChecked==true;
            int count=pages.Count(Included);
            Text("GuiCount").Text=count+" / "+pages.Count(p=>target.Supports(p.Layout));
            Text("GuiPrompt").Visibility=term==""?Visibility.Visible:Visibility.Collapsed;
            Btn("GuiClearSearch").Visibility=term==""?Visibility.Collapsed:Visibility.Visible;
            Btn("GuiNone").IsEnabled=pages.Any(p=>p.Enabled);
            var shown=new HashSet<string>();
            for(int i=0;i<pages.Length;i++) {
                var page=pages[i];bool active=i==activeGui;
                var layout=page.Layout;
                string extra=layout.ChestRows==3?" barrel ender single chest":layout.ChestRows==6?" double chest":layout.Id=="inventory"?" crafting 2×2":layout.Id=="crafting_table"?" crafting 3×3":layout.Id=="villager"?" villager trade":layout.Id=="horse"?" horse donkey mule":layout.Id=="hopper"?" hopper":"";
                string hay=layout.Title+" "+layout.Group+" "+layout.Id+extra;
                bool supported=target.Supports(layout);
                bool visible=(!enabledOnly || Included(page)) && hay.IndexOf(term,StringComparison.CurrentCultureIgnoreCase)>=0;
                if(visible)shown.Add(layout.Group);
                guiChecks[i].IsEnabled=supported;
                guiLabels[i].Text=supported?layout.Title:layout.Title+" · 1.20.4+";
                guiRows[i].Opacity=supported?1:.6;
                guiRows[i].Visibility=visible?Visibility.Visible:Visibility.Collapsed;
                guiRows[i].Background=active?Brush("#35304F"):Brush("#00000000");
                guiRows[i].BorderBrush=active?Brush("#7960B5"):Brush("#00000000");
                guiLabels[i].Foreground=Brush(active?"#F2EBFF":page.Enabled?"#86E9D2":"#C9CADB");
                guiChecks[i].IsChecked=Included(page);
            }
            foreach(var head in headers)head.Value.Visibility=shown.Contains(head.Key)?Visibility.Visible:Visibility.Collapsed;
            emptyList.Visibility=shown.Count==0?Visibility.Visible:Visibility.Collapsed;
            emptyList.Text=enabledOnly && count==0?"No layouts selected. Clear the filter and check a layout.":"No matches. Change your search or filter.";
            Check("Include").IsEnabled=target.Supports(Active.Layout);
            Check("Include").IsChecked=Included(Active);
            Check("Include").Content=!target.Supports(Active.Layout)?"Unavailable":Active.Enabled?"In ZIP":"Add to ZIP";
            Check("Include").Foreground=Brush(Included(Active)?"#88E6D1":"#CFC9EB");
            Text("GuiTitle").Text=Active.Layout.Title;
            Text("GuiTitle").ToolTip=Active.Layout.Hint;
            Btn("Export").IsEnabled=count>0;
            Btn("Export").ToolTip=count==0?"Check at least one layout to export.":"Export "+count+" selected layout(s) for Minecraft "+target.Game+".";
            Btn("GuiMenu").ToolTip="Selected layouts — "+count;
        }
        void StorePage() {
            Active.Options=settings.Copy();Active.Media=clip.File??"";
            Active.Offset=clip.Offset;Active.Position=position;Active.Playing=playing;
            Active.Avatar=Check("Avatar").IsChecked==true;
        }
        void RestorePage() {
            var p=Active;
            settings=p.Options.Copy();
            syncing=true;
            Slide("Zoom").Value=settings.Zoom*100;Slide("Shade").Value=settings.Shade;
            Slide("Dim").Value=settings.Dim;Slide("Speed").Value=settings.Speed*100;
            Check("TitleBg").IsChecked=settings.TitleBg;
            Check("Avatar").IsChecked=p.Avatar;
            Check("Still").IsChecked=settings.Still;Check("Pixel").IsChecked=settings.Pixel;
            syncing=false;
            SetRange(settings.Start,settings.End==0?clip.Length:settings.End);
            position=Clamp(p.Position,0,plan.Duration-1);playing=p.Playing && clip.Motion && !settings.Still;
            clock.Restart();Draw(true);RefreshList();
        }
        async Task<bool> GoTo(int index) {
            if(Busy || cutting)return false;
            if(index!=activeGui){
                if(!await ApplyTrim())return false;
                StorePage();
                var target=pages[index];
                if(clip.File!=target.Media || clip.Offset!=target.Offset){
                    Clip next=null;
                    if(!await Run("Loading layout · "+target.Layout.Title,(progress,token)=>next=target.Open(progress,token),true)){
                        next?.Dispose();RefreshList();return false;
                    }
                    clip.Dispose();clip=next;
                }
                activeGui=index;RestorePage();
            }
            if(compact){menuOpen=false;LayoutMenu();}
            return true;
        }
        async Task Export() {
            if(Busy || cutting)return;
            if(!pages.Any(Included)){Error("Check the layouts you want to export.");return;}
            if(Included(Active) && !await ApplyTrim())return;
            StorePage();
            var version=target;
            var export=pages.Where(Included).Select(x=>x.Snapshot()).ToArray();
            string title=export.Length==1?export[0].Layout.Id:"GUI-"+export.Length;
            var d=new SaveFileDialog {Title="Export for Minecraft "+version.Game,Filter="Minecraft resource pack|*.zip",DefaultExt=".zip",AddExtension=true,OverwritePrompt=true,FileName="CustomGUI-"+title+"-"+version.Game+".zip"};
            if(d.ShowDialog(Window)!=true)return;
            string file=d.FileName;
            if(!string.Equals(Path.GetExtension(file),".zip",StringComparison.OrdinalIgnoreCase)){Error("The pack filename must end in .zip.");return;}
            string mod=null;
            if(await Run("Exporting layouts ("+export.Length+")…",(progress,token)=>mod=Pack.ExportMany(file,export,progress,token,version)))Help(file,mod);
        }
    }
}
