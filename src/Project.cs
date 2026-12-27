using System;
using System.IO;
using System.Linq;
using System.Xml;
using System.Globalization;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Kadr {
    internal static class Project {
        static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
        public static void Write(string file,GuiPage[] pages,int index) {
            var temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            try {
                using(var writer=XmlWriter.Create(temp,new XmlWriterSettings{Indent=true})) {
                    void Attr(string name,object value)=>writer.WriteAttributeString(name,Convert.ToString(value,Inv));
                    writer.WriteStartElement("Kadr");
                    Attr("format",12);Attr("active",pages[index].Layout.Id);
                    foreach(var page in pages) {
                        var s=page.Options;
                        writer.WriteStartElement("gui");
                        Attr("id",page.Layout.Id);Attr("enabled",page.Enabled);Attr("source",page.Media);
                        Attr("offset",page.Offset);Attr("time",page.Position);Attr("play",page.Playing);
                        Attr("avatar",page.Avatar);Attr("keep",s.KeepCraft);Attr("title",s.TitleBg);
                        Attr("mode",s.Mode);Attr("color",s.Theme);Attr("scale",s.Scale);Attr("fps",s.Fps);
                        Attr("from",s.Start);Attr("to",s.End);Attr("dim",s.Dim);Attr("shade",s.Shade);
                        Attr("zoom",s.Zoom);Attr("x",s.X);Attr("y",s.Y);Attr("speed",s.Speed);Attr("pixel",s.Pixel);Attr("still",s.Still);
                        writer.WriteEndElement();
                    }
                    writer.WriteEndElement();
                }
                if(File.Exists(file))File.Replace(temp,file,null);
                else File.Move(temp,file);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        static string Local(string path) {
            if(string.IsNullOrEmpty(path))return "";
            if(path.Length<3||!char.IsLetter(path[0])||path[1]!=':'||path[2]!='\\'||path.IndexOf(':',2)>=0)
                throw new InvalidDataException("Użyj lokalnej ścieżki do materiału.");
            return Path.GetFullPath(path);
        }
        public static GuiPage[] Read(string file,out int index) {
            var doc=new XmlDocument{XmlResolver=null};
            using(var reader=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=512000}))doc.Load(reader);
            var root=doc.DocumentElement;
            if(root==null || root.Name!="Kadr" || root.GetAttribute("format")!="12")
                throw new InvalidDataException("To nie jest projekt Custom GUI Creator 1.2.");
            var pages=GuiLayout.All.Select(x=>new GuiPage(x)).ToArray();
            index=Array.FindIndex(pages,x=>x.Layout.Id==root.GetAttribute("active"));
            if(index<0)throw new InvalidDataException("Nieznany ekran w projekcie.");
            var seen=new HashSet<string>();
            foreach(XmlElement e in root.SelectNodes("gui")){
                string id=e.GetAttribute("id");
                var page=pages.FirstOrDefault(x=>x.Layout.Id==id);
                if(page==null||!seen.Add(id))throw new InvalidDataException("Nieznany lub powtórzony ekran.");
                double Num(string name,double lo,double hi) {
                    var n=double.Parse(e.GetAttribute(name),NumberStyles.Float,Inv);
                    if(!(n>=lo && n<=hi))throw new InvalidDataException("Wartość poza zakresem: "+name);
                    return n;
                }
                int Int(string name,int lo,int hi)=>(int)Num(name,lo,hi);
                bool Flag(string name)=>bool.Parse(e.GetAttribute(name));
                page.Media=Local(e.GetAttribute("source"));page.Enabled=Flag("enabled");
                page.Offset=Int("offset",0,2000000000);page.Position=Num("time",0,120000);
                page.Playing=Flag("play");page.Avatar=Flag("avatar");
                var s=page.Options;s.TitleBg=Flag("title");s.KeepCraft=id=="inventory"&&Flag("keep");
                s.Mode=Int("mode",0,2);s.Theme=Int("color",0,4);s.Scale=Int("scale",1,4);s.Fps=Int("fps",5,30);
                s.Start=Int("from",0,11999);s.End=Int("to",0,12000);s.Dim=Int("dim",0,100);s.Shade=Int("shade",0,100);
                s.Zoom=Num("zoom",.2,4);s.X=Num("x",-3.5,3.5);s.Y=Num("y",-3.5,3.5);s.Speed=Num("speed",.25,4);
                s.Pixel=Flag("pixel");s.Still=Flag("still");
                if((s.End!=0 && s.End<=s.Start) || !new[]{5,10,15,20,30}.Contains(s.Fps))
                    throw new InvalidDataException("Nieprawidłowy wycinek lub FPS.");
            }
            return pages;
        }
    }

    internal sealed partial class Studio {
        async Task SaveProject() {
            if(Busy || cutting || !await ApplyTrim())return;
            StorePage();
            var dialog=new SaveFileDialog {Title="Zapisz projekt i ścieżki do materiałów",DefaultExt=".kadr",AddExtension=true,OverwritePrompt=true,Filter="Projekt Custom GUI Creator|*.kadr",FileName="Moje-GUI.kadr"};
            if(dialog.ShowDialog(Window)!=true)return;
            try {
                if(!dialog.FileName.EndsWith(".kadr",StringComparison.OrdinalIgnoreCase))throw new IOException("Użyj rozszerzenia .kadr.");
                Project.Write(dialog.FileName,pages,activeGui);
                Window.Title="Custom GUI Creator 1.2   •   "+Path.GetFileName(dialog.FileName);
                Text("Gesture").Text="Zapisano projekt. Zachowaj pliki źródłowe w ich folderach.";
            }catch(Exception e){Error("Nie udało się zapisać projektu.\n\n"+e.GetBaseException().Message);}
        }
        async Task OpenProject(string file) {
            if(Busy || cutting)return;
            if(file==null){
                var d=new OpenFileDialog{Title="Wczytaj projekt Custom GUI Creator",Filter="Projekt Custom GUI Creator|*.kadr",CheckFileExists=true};
                if(d.ShowDialog(Window)!=true)return;
                file=d.FileName;
            }
            Clip next=null;
            try {
                var loaded=Project.Read(file,out int number);
                if(!await Run("Wczytuję projekt…",(progress,token)=>{
                    next=loaded[number].Open(progress,token);
                },true))return;
                clip.Dispose();clip=next;next=null;
                pages=loaded;activeGui=number;
                Box("GuiSearch").Clear(); Check("GuiFilter").IsChecked=false;
                RestorePage();Window.Title="Custom GUI Creator 1.2   •   "+Path.GetFileName(file);
            }catch(Exception e){Error("Nie udało się wczytać projektu.\n\n"+e.GetBaseException().Message);}
            finally{next?.Dispose();}
        }
    }
}
