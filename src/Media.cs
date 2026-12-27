using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Threading;

namespace Kadr {
    internal sealed class Clip : IDisposable {
        public const int Limit=12000;
        public readonly List<Bitmap> Frames=new List<Bitmap>();
        public readonly List<int> Times=new List<int>();
        public int Width,Height,Length,Total,Offset;
        public string File="", Name="";
        public bool IsDemo;
        public bool Motion => Frames.Count>1;
        public Bitmap At(int ms) {
            var n=Times.BinarySearch(ms);
            return Frames[n>=0 ? n : Math.Max(0, ~n-1)];
        }
        public void Add(Bitmap frame,int ms) {Times.Add(Frames.Count==0 ? 0 : ms); Frames.Add(frame);}
        public void Dispose() {foreach(var b in Frames) b.Dispose(); Frames.Clear(); Times.Clear();}
        public static void Guard(int w,int h) {
            if(w<=0 || h<=0 || w>30000 || h>30000 || (long)w*h>85000000L)
                throw new InvalidDataException("The image is too large. Choose a smaller file.");
        }
        public static Bitmap Fit(Image image,int count) {
            int w=image.Width,h=image.Height;
            Guard(w,h);
            double scale=Math.Min(1,Math.Min(4096.0/Math.Max(w,h),Math.Sqrt((230*1024*1024.0)/(4.0*w*h*count))));
            int rw=Math.Max(1,(int)Math.Round(w*scale)),rh=Math.Max(1,(int)Math.Round(h*scale));
            var bmp=new Bitmap(rw,rh,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(bmp)) {
                g.CompositingMode=CompositingMode.SourceCopy;
                if(rw==w && rh==h) g.DrawImage(image,new Rectangle(0,0,w,h),0,0,w,h,GraphicsUnit.Pixel);
                else {
                    g.InterpolationMode=InterpolationMode.HighQualityBilinear;
                    g.PixelOffsetMode=PixelOffsetMode.Half;
                    using(var attr=new ImageAttributes()) {
                        attr.SetWrapMode(WrapMode.TileFlipXY);
                        g.DrawImage(image,new Rectangle(0,0,rw,rh),0,0,w,h,GraphicsUnit.Pixel,attr);
                    }
                }
            }
            return bmp;
        }
        public static Clip Open(string file,int from,Action<int> progress,CancellationToken cancel,bool oneFrame=false) {
            var clip=new Clip {File=Path.GetFullPath(file),Name=Path.GetFileName(file),Offset=from};
            try {
                if(!System.IO.File.Exists(clip.File)) throw new FileNotFoundException("The file does not exist.");
                var ext=Path.GetExtension(file).ToLowerInvariant();
                if(ext==".png" || ext==".jpg" || ext==".jpeg" || ext==".bmp" || ext==".gif" || ext==".tif" || ext==".tiff") {
                    using(var fs=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
                    using(var img=Image.FromStream(fs,false,true)) {
                        Guard(img.Width,img.Height);
                        bool gif=img.RawFormat.Guid==ImageFormat.Gif.Guid;
                        int n=gif && Array.IndexOf(img.FrameDimensionsList,FrameDimension.Time.Guid)>=0 ? img.GetFrameCount(FrameDimension.Time) : 1;
                        if(n==1 && Array.IndexOf(img.PropertyIdList,274)>=0) {
                            byte orientation=img.GetPropertyItem(274).Value[0];
                            var turns=new [] {0,0,4,2,6,5,1,7,3};
                            if(orientation>1 && orientation<9) img.RotateFlip((RotateFlipType)turns[orientation]);
                        }
                        clip.Width=img.Width; clip.Height=img.Height;
                        if(n==1) {
                            clip.Add(Fit(img,1),0);
                            clip.Length=clip.Total=1000;
                        } else {
                            if(n>100000) throw new InvalidDataException("This GIF contains too many frames.");
                            byte[] delays=Array.IndexOf(img.PropertyIdList,0x5100)>=0 ? img.GetPropertyItem(0x5100).Value : new byte[0];
                            int[] ends=new int[n];
                            for(int i=0;i<n;++i) {
                                int d=i*4+4<=delays.Length ? BitConverter.ToInt32(delays,i*4) : 10;
                                clip.Total=checked(clip.Total+(d<=0 ? 100 : Math.Min(60000,d)*10));
                                ends[i]=clip.Total;
                            }
                            if(from>=clip.Total) throw new InvalidDataException("Select a start time before the end of the GIF.");
                            clip.Length=Math.Min(clip.Total-from,Limit);
                            int count=Math.Min(n,1+(int)Math.Ceiling(clip.Length*.03));
                            int last=-100;
                            for(int i=0;i<n;++i) {
                                cancel.ThrowIfCancellationRequested();
                                int t=Math.Max(0,(i==0 ? 0 : ends[i-1])-from);
                                if(ends[i]<=from) continue;
                                if(t>=clip.Length) break;
                                if(t-last<33 && ends[i]-from<=last+33) continue;
                                img.SelectActiveFrame(FrameDimension.Time,i);
                                clip.Add(Fit(img,oneFrame?100:count),t); last=t; progress(t*100/clip.Length);
                                if(oneFrame) break;
                            }
                        }
                    }
                } else if(ext==".mp4" || ext==".m4v" || ext==".mov" || ext==".avi" || ext==".wmv" || ext==".mkv" || ext==".webm") {
                    Video.Read(clip,from,progress,cancel,oneFrame);
                } else throw new InvalidDataException("Choose an image, a GIF or a supported video file.");
                cancel.ThrowIfCancellationRequested();
                progress(100);
                return clip;
            } catch { clip.Dispose(); throw; }
        }
    }
}
