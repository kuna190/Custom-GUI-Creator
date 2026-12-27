using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Windows.Media.Imaging;

class ExeSmoke {
    const BindingFlags Methods=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static void Require(bool ok,string detail) { if(!ok) throw new Exception(detail); }
    static void Click(ButtonBase b){ b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); }
    [STAThread] public static int Main(string[] args) {
        Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("en-US");
        var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
        var assembly=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        var studio=assembly.GetType("Kadr.Studio",true);
        app.Dispatcher.BeginInvoke(new Action(async()=>{
            try {
                var instance=Activator.CreateInstance(studio);
                var win=(Window)studio.GetProperty("Window").GetValue(instance);
                var ui=(FrameworkElement)win.Content;
                ui.Measure(new Size(1104,768)); ui.Arrange(new Rect(0,0,1104,768)); ui.UpdateLayout();
                T control<T>(string name) where T:FrameworkElement => (T)win.FindName(name);
                var seek=control<Slider>("Seek");
                await Task.Delay(350);
                Require(seek.Value>0 && seek.Value<4000,"no motion");
                Click(control<Button>("Play"));
                double time=seek.Value;
                await Task.Delay(180);
                Require(seek.Value==time,"play/pause");
                Require(control<UniformGrid>("CraftGroup").Children.Count==2,"two crafting modes");
                foreach(string file in new[]{"proba.jpg","proba.gif","proba.mp4","proba.png","orient.mp4"}) {
                    studio.GetMethod("Import").Invoke(instance,new object[]{Path.GetFullPath(file)});
                    for(int i=0;i<800 && control<Border>("Busy").Visibility==Visibility.Visible;i++) await Task.Delay(25);
                    Require(control<TextBlock>("FileName").Text==file,"import "+file);
                    bool motion=file.EndsWith(".gif")||file.EndsWith(".mp4");
                    Require(seek.IsEnabled==motion,"timeline "+file);
                    Require((control<Button>("Cut").Visibility==Visibility.Visible)==motion,"cut control "+file);
                    Click((Button)control<UniformGrid>("ScaleGroup").Children[3]);
                    control<Slider>("Zoom").Value=135;
                    control<Slider>("Shade").Value=50;
                    control<Slider>("Dim").Value=18;
                    var img=(BitmapSource)control<Image>("CanvasImage").Source;
                    Require(img.PixelWidth==704 && img.PixelHeight==664,"size");
                    if(motion) {
                        control<Slider>("Speed").Value=200;
                        control<TextBox>("From").Text="0,2";
                        control<TextBox>("To").Text="0,8";
                        bool result=await (Task<bool>)studio.GetMethod("ApplyTrim",Methods).Invoke(instance,null);
                        Require(result && seek.Maximum==299,"in/out & speed");
                        var still=control<CheckBox>("Still");
                        still.IsChecked=true;Click(still);seek.Value=125;
                        Require(!control<Button>("Play").IsEnabled && seek.Value==125,"freeze-frame");
                    }
                    Console.WriteLine("OK EXE controls "+file);
                }
                if(File.Exists("dlugi.mp4")){
                    studio.GetMethod("Import").Invoke(instance,new object[]{Path.GetFullPath("dlugi.mp4")});
                    for(int i=0;i<800 && control<Border>("Busy").Visibility==Visibility.Visible;i++) await Task.Delay(25);
                    Require(seek.Maximum==11999,"default length");
                    Click(control<Button>("Cut"));
                    var absolute=control<Slider>("SourceSeek");
                    Require(absolute.Maximum==14000,"full movie timeline");
                    absolute.Value=12100;Click(control<Button>("InHere"));
                    absolute.Value=13400;Click(control<Button>("OutHere"));
                    for(int i=0;i<800 && control<Border>("FrameStatus").Visibility==Visibility.Visible;i++) await Task.Delay(25);
                    Require(control<Image>("CutPreview").Source!=null && control<Border>("FrameStatus").Visibility!=Visibility.Visible,"late frame preview");
                    Click(control<Button>("CutOK"));
                    for(int i=0;i<800 && control<Border>("Busy").Visibility==Visibility.Visible;i++) await Task.Delay(25);
                    Require(seek.Maximum==1299,"late visual trim");
                    Click(control<Button>("Cut"));
                    Click(control<Button>("CutReset"));
                    Click(control<Button>("CutCancel"));
                    Require(seek.Maximum==1299,"cancel preserves trim");
                    Console.WriteLine("OK EXE trim dialog + preview + cancel, 12.1 to 13.4 seconds");
                    control<TextBox>("From").Text="12,2"; control<TextBox>("To").Text="13,3";
                    bool result=await (Task<bool>)studio.GetMethod("ApplyTrim",Methods).Invoke(instance,null);
                    Require(result && seek.Maximum==1099,"late segment");
                    Console.WriteLine("OK EXE late segment, 12.2 to 13.3 seconds");
                }
                var list=control<StackPanel>("GuiRows");
                var rows=new System.Collections.Generic.List<DockPanel>();
                foreach(UIElement el in list.Children)if(el is Border row)rows.Add((DockPanel)row.Child);
                async Task WaitIdle() {
                    for(int i=0;i<1200 && control<Border>("Busy").Visibility==Visibility.Visible;i++)await Task.Delay(25);
                    Require(control<Border>("Busy").Visibility!=Visibility.Visible,"timeout switching tabs");
                }
                async Task Choose(int i){Click((Button)rows[i].Children[1]);await WaitIdle();}
                var selected=(CheckBox)rows[1].Children[0];
                var game=control<ComboBox>("Game");
                Require(game.Items.Count==10 && game.Text=="Java 1.21.10","default version and versions");
                var crafter=(CheckBox)rows[13].Children[0];
                crafter.IsChecked=true;Click(crafter);await WaitIdle();
                control<Slider>("Zoom").Value=157;
                game.SelectedIndex=9;
                Require(!crafter.IsEnabled && !control<Button>("Export").IsEnabled && control<TextBlock>("GuiCount").Text=="0 / 33","legacy excludes crafter");
                game.SelectedIndex=0;
                Require(crafter.IsChecked==true && control<Button>("Export").IsEnabled && control<Slider>("Zoom").Value==157,"restore unavailable layout");
                Click(control<Button>("GuiNone"));
                foreach(var choice in game.Items){
                    game.SelectedItem=choice;
                    Require(control<TextBlock>("GuiCount").Text=="0 / "+(game.Text=="Java 1.20.1"?"33":"34"),"version layout count");
                }
                game.SelectedIndex=1;
                Console.WriteLine("OK EXE ten versions, unavailable layout, restored draft");
                selected.IsChecked=true;Click(selected);await WaitIdle();
                Require(control<TextBlock>("GuiCount").Text=="1 / 34" && control<TextBlock>("GuiTitle").Text.Contains("27"),"check only 27");
                Require(control<DockPanel>("InventoryTools").Visibility==Visibility.Collapsed,"inventory-specific options");
                studio.GetMethod("Import").Invoke(instance,new object[]{Path.GetFullPath("proba.gif")});
                await WaitIdle();
                control<Slider>("Zoom").Value=123;
                control<Slider>("Speed").Value=150;
                Click((Button)control<UniformGrid>("ScaleGroup").Children[2]);
                await Choose(3);
                Require(control<Slider>("Zoom").Value==100 && !control<CheckBox>("Include").IsChecked.Value,"crafting untouched");
                studio.GetMethod("Import").Invoke(instance,new object[]{Path.GetFullPath("proba.png")});await WaitIdle();
                Require(control<TextBlock>("GuiCount").Text=="1 / 34" && !seek.IsEnabled,"draft not included");
                await Choose(1);
                var chestImage=(BitmapSource)control<Image>("CanvasImage").Source;
                Require(control<TextBlock>("FileName").Text=="proba.gif" && control<Slider>("Zoom").Value==123 &&
                    control<Slider>("Speed").Value==150 && chestImage.PixelHeight==501,"restore chest GIF & settings");
                await Choose(0);
                Require(control<TextBlock>("FileName").Text=="dlugi.mp4" && seek.Maximum==1099,"restore late trim");
                await Choose(3);
                Require(control<TextBlock>("FileName").Text=="proba.png","restore crafting photo");
                control<TextBox>("GuiSearch").Text="27";
                Require(((Border)rows[1].Parent).Visibility==Visibility.Visible && ((Border)rows[2].Parent).Visibility==Visibility.Collapsed,"filter");
                control<TextBox>("GuiSearch").Clear();
                Click(control<Button>("GuiNone"));
                Require(!control<Button>("Export").IsEnabled,"empty disabled export");
                if(File.Exists("saved.kadr")){
                    await (Task)studio.GetMethod("OpenProject",Methods).Invoke(instance,new object[]{Path.GetFullPath("saved.kadr")});
                    Require(game.Text=="Java 1.21.4" && control<TextBlock>("GuiCount").Text=="3 / 34" && control<Slider>("Zoom").Value==160,"project loaded");
                }
                Console.WriteLine("OK EXE per-GUI settings, video, GIF, photo, disabled draft, filter, restored project");
                win.Close(); app.Shutdown(0);
            } catch(Exception e) {Console.WriteLine(e);app.Shutdown(1);}
        }));
        return app.Run();
    }
}
