using System;
using System.IO;
using System.Threading;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media.Imaging;

[assembly: AssemblyTitle("Custom GUI Creator")]
[assembly: AssemblyDescription("Kreator teł GUI do Minecraft Java Edition")]
[assembly: AssemblyProduct("Custom GUI Creator")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace Kadr {
    public static class App {
        public static Window WindowFrom(string id) {
            using(var src=Pack.Resource(id)) {
                var win=(Window)XamlReader.Load(src);
                using(var ico=Pack.Resource("app.ico")) {
                    var dec=BitmapDecoder.Create(ico,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    win.Icon=dec.Frames[dec.Frames.Count-1];
                }
                return win;
            }
        }
        [STAThread] public static int Main(string[] args) {
            Thread.CurrentThread.CurrentCulture=CultureInfo.GetCultureInfo("pl-PL");
            Thread.CurrentThread.CurrentUICulture=CultureInfo.GetCultureInfo("pl-PL");
            try {
                var app=new Application();
                var studio=new Studio();
                var win=studio.Window;
                if(args.Length==1 && (File.Exists(args[0])||Directory.Exists(args[0]))) win.Loaded+=(o,e)=>studio.Import(args[0]);
                return app.Run(win);
            } catch(Exception e) {
                MessageBox.Show("Nie udało się uruchomić edytora.\n\n"+e.GetBaseException().Message,"Custom GUI Creator",MessageBoxButton.OK,MessageBoxImage.Error);
                return 1;
            }
        }
    }
}
