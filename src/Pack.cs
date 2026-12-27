using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.IO.Compression;
using System.Reflection;
using System.Drawing;
using System.Drawing.Imaging;
using System.Text;
using System.Threading;

namespace Kadr {
    internal static class Pack {
        public const string Inventory="assets/minecraft/textures/gui/container/inventory.png";
        const string Base="assets/kadr/";
        public static Stream Resource(string name) {
            var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if(stream==null) throw new InvalidDataException("Missing application resource " + name);
            return stream;
        }
        static void Entry(ZipArchive zip,string name,byte[] buffer) {
            using(var output=zip.CreateEntry(name,CompressionLevel.NoCompression).Open()) output.Write(buffer,0,buffer.Length);
        }
        static void Png(ZipArchive zip,string name,Bitmap image) {
            using(var buffer=new MemoryStream()) {
                image.Save(buffer,ImageFormat.Png);
                Entry(zip,name,buffer.ToArray());
            }
        }
        public static byte[] Manifest(Plan p) {
            int t=p.Duration;
            return new byte[]{75,68,82,49,(byte)(p.Count>>8),(byte)p.Count,(byte)(t>>24),(byte)(t>>16),(byte)(t>>8),(byte)t,(byte)p.Columns,(byte)p.Rows};
        }
        static void WriteGui(ZipArchive zip,Clip clip,Settings s,Plan p,bool first,bool routed,Action<int> progress,CancellationToken cancel) {
            var spec=s.Gui;
            if(!routed || first) {
                using(var still=Render.Make(clip.At(p.Start),s,p.Scale,!routed)) {
                    if(!routed) Png(zip,spec.Texture,still);
                    if(first) using(var icon=new Bitmap(128,128))
                    using(var g=Graphics.FromImage(icon)) {
                        int side=Math.Min(spec.Width,spec.Height);
                        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(still,new Rectangle(0,0,128,128),new Rectangle(((routed?0:spec.U)+(spec.Width-side)/2)*p.Scale,((routed?0:spec.V)+(spec.Height-side)/2)*p.Scale,side*p.Scale,side*p.Scale),GraphicsUnit.Pixel);
                        Png(zip,"pack.png",icon);
                    }
                }
            }
            if(!p.Motion && !routed) return;
            string key=s.Key;
            Entry(zip,Base+(key=="inventory"?"inventory":"gui/"+key)+".bin",Manifest(p));
            string stem=Base+"textures/kadr/"+(key=="inventory"?"":key+"/");
            int w=spec.Width*p.Scale,h=spec.Height*p.Scale;
            for(int page=0;page<p.Pages;page++) {
                cancel.ThrowIfCancellationRequested();
                using(var sheet=new Bitmap(p.Columns*w,p.PageRows(page)*h,PixelFormat.Format32bppPArgb)) {
                    using(var g=Graphics.FromImage(sheet)) {
                        g.CompositingMode=System.Drawing.Drawing2D.CompositingMode.SourceCopy;
                        for(int i=0;i<p.Capacity;++i) {
                            int index=page*p.Capacity+i;
                            if(index>=p.Count) break;
                            cancel.ThrowIfCancellationRequested();
                            using(var frame=Render.Make(clip.At(p.FrameTime(index)),s,p.Scale))
                                g.DrawImageUnscaled(frame,(i%p.Columns)*w,(i/p.Columns)*h);
                            progress((index+1)*100/p.Count);
                        }
                    }
                    Png(zip,stem+"page_"+page+".png",sheet);
                }
            }
        }
        static string Temp(string file)=>Path.Combine(Path.GetDirectoryName(file),".kadr-"+Guid.NewGuid().ToString("N")+".tmp");
        static void Commit(string tmp,string file) {
            if(File.Exists(file)) File.Replace(tmp,file,null);
            else File.Move(tmp,file);
        }
        public static string WriteMod(string file,GameTarget target,bool replace=false) {
            if(File.Exists(file) && !replace) {
                using(var existing=File.OpenRead(file))
                using(var embedded=Resource(target.Resource)) {
                    if(existing.Length!=embedded.Length) throw new IOException("This folder already contains a different version of the mod. Choose a new folder or save the mod separately.");
                    for(int i=0;i<existing.Length;i++)
                        if(existing.ReadByte()!=embedded.ReadByte()) throw new IOException("A different mod file has the same name. Choose another folder.");
                }
                return file;
            }
            string tmp=Temp(file);
            try {
                using(var resource=Resource(target.Resource))
                using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)) resource.CopyTo(output);
                Commit(tmp,file);
                return file;
            } finally { if(File.Exists(tmp)) File.Delete(tmp); }
        }
        public static string Export(string file,Clip clip,Settings s,Action<int> progress,CancellationToken cancel) {
            return Build(file,new[]{new GuiPage(s.Gui){Options=s,Enabled=true}},clip,progress,cancel,GameTarget.Default);
        }
        public static string ExportMany(string file,IEnumerable<GuiPage> pages,Action<int> progress,CancellationToken cancel,GameTarget target=null) {
            return Build(file,pages.Where(x=>x.Enabled).Select(x=>x.Snapshot()).ToArray(),null,progress,cancel,target??GameTarget.Default);
        }
        static string Build(string file,GuiPage[] pages,Clip supplied,Action<int> progress,CancellationToken cancel,GameTarget target) {
            if(pages.Length==0) throw new InvalidOperationException("Check at least one layout.");
            if(pages.Any(p=>!target.Supports(p.Layout))) throw new InvalidDataException("Layout unavailable in Minecraft "+target.Game+".");
            if(pages.Select(x=>x.Layout.Id).Distinct().Count()!=pages.Length) throw new InvalidDataException("Duplicate layout.");
            file=Path.GetFullPath(file);
            string tmp=Temp(file);
            bool needsMod=false;
            int expected=2;
            try {
                using(var output=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var zip=new ZipArchive(output,ZipArchiveMode.Create,false)) {
                    string label=pages.Length==1?pages[0].Layout.Title:"Selected layouts ("+pages.Length+")";
                    Entry(zip,"pack.mcmeta",Encoding.UTF8.GetBytes(target.Metadata(label)));
                    for(int i=0;i<pages.Length;i++) {
                        cancel.ThrowIfCancellationRequested();
                        var page=pages[i];Clip clip=null;
                        try {
                            clip=supplied??page.Open(n=>progress((i*100+n/5)*97/(100*pages.Length)),cancel);
                            var s=supplied==null?page.ForExport(clip):page.Options;
                            var plan=new Plan(clip,s);
                            bool routed=target.Routed(s);
                            WriteGui(zip,clip,s,plan,i==0,routed,n=>progress((i*100+20+n*4/5)*97/(100*pages.Length)),cancel);
                            needsMod|=plan.Motion || routed;
                            expected+=(routed?0:1)+(plan.Motion||routed?1+plan.Pages:0);
                        } catch(OperationCanceledException){throw;}
                          catch(Exception e){throw new InvalidDataException(page.Layout.Title+" — "+e.GetBaseException().Message);}
                        finally{if(supplied==null)clip?.Dispose();}
                    }
                }
                cancel.ThrowIfCancellationRequested();
                using(var z=ZipFile.OpenRead(tmp)) {
                    if(z.GetEntry("pack.png")==null || z.GetEntry("pack.mcmeta")==null || z.Entries.Count!=expected ||
                        z.Entries.Select(e=>e.FullName).Distinct().Count()!=expected ||
                        pages.Any(x=>z.GetEntry(target.Routed(x.Options)?Base+(x.Options.Key=="inventory"?"inventory":"gui/"+x.Options.Key)+".bin":x.Layout.Texture)==null))
                        throw new InvalidDataException("The exported pack failed validation.");
                }
                string mod=needsMod?WriteMod(Path.Combine(Path.GetDirectoryName(file),target.ModName),target):null;
                Commit(tmp,file);
                progress(100);
                return mod;
            } finally {if(File.Exists(tmp)) File.Delete(tmp);}
        }
    }
}
