using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;

namespace Kadr {
    // All COM objects are local to the same worker. No sound stream is selected.
    internal static class Video {
        const int VideoStream = -4, AllStreams = -2, MediaSource = -1;
        static Guid Processing = new Guid("fb394f3d-ccf1-42ee-bbb3-f9b845d5681d");
        static Guid Major = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        static Guid Subtype = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        static Guid VideoType = new Guid("73646976-0000-0010-8000-00aa00389b71");
        static Guid RGB32 = new Guid("00000016-0000-0010-8000-00aa00389b71");
        static Guid Size = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        static Guid Pitch = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
        static Guid Rotation = new Guid("c380465d-2271-428c-9b83-ecea3b4a85c1");
        static Guid Duration = new Guid("6c990d33-bb8e-477a-8598-0d5d96fcd88a");
        [StructLayout(LayoutKind.Explicit, Size=24)]
        struct Variant { [FieldOffset(0)] public ushort type; [FieldOffset(8)] public long value; }
        [DllImport("mfplat.dll")] static extern int MFStartup(int version, int flags);
        [DllImport("mfplat.dll")] static extern int MFShutdown();
        [DllImport("mfplat.dll")] static extern int MFCreateAttributes(out IntPtr attr, int capacity);
        [DllImport("mfplat.dll")] static extern int MFCreateMediaType(out IntPtr type);
        [DllImport("mfreadwrite.dll", CharSet=CharSet.Unicode, ExactSpelling=true)]
        static extern int MFCreateSourceReaderFromURL(string name, IntPtr attr, out IntPtr reader);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Variant value);
        delegate int SetUInt(IntPtr self, ref Guid key, int value);
        delegate int GetUInt(IntPtr self, ref Guid key, out int value);
        delegate int GetLong(IntPtr self, ref Guid key, out long value);
        delegate int SetGuid(IntPtr self, ref Guid key, ref Guid value);
        delegate int Select(IntPtr self, int stream, int on);
        delegate int SetFormat(IntPtr self, int stream, IntPtr reserved, IntPtr type);
        delegate int GetFormat(IntPtr self, int stream, out IntPtr type);
        delegate int GetDuration(IntPtr self, int index, ref Guid code, out Variant duration);
        delegate int Seek(IntPtr self, ref Guid format, ref Variant to);
        delegate int Next(IntPtr self, int stream, int control, out int actual, out int flags, out long time, out IntPtr sample);
        delegate int ToBuffer(IntPtr self, out IntPtr buffer);
        delegate int Lock(IntPtr self, out IntPtr address, out int max, out int length);
        delegate int Unlock(IntPtr self);
        static T Method<T>(IntPtr obj, int slot) where T:Delegate {
            return Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(obj), slot * IntPtr.Size));
        }
        static void Check(int result) { if(result < 0) Marshal.ThrowExceptionForHR(result); }
        static void Release(IntPtr obj) { if(obj!=IntPtr.Zero) Marshal.Release(obj); }

        public static void Read(Clip clip, int from, Action<int> progress, CancellationToken token, bool oneFrame=false) {
            IntPtr attrs=IntPtr.Zero, reader=IntPtr.Zero, type=IntPtr.Zero, fmt=IntPtr.Zero, native=IntPtr.Zero;
            Check(MFStartup(0x00020070, 0));
            try {
                Check(MFCreateAttributes(out attrs, 1));
                Check(Method<SetUInt>(attrs,21)(attrs,ref Processing,1));
                Check(MFCreateSourceReaderFromURL(clip.File,attrs,out reader));
                var select=Method<Select>(reader,4);
                Check(select(reader,AllStreams,0)); Check(select(reader,VideoStream,1));
                int rotation=0;
                if(Method<GetFormat>(reader,6)(reader,VideoStream,out native)>=0)
                    Method<GetUInt>(native,7)(native,ref Rotation,out rotation);
                Variant duration;
                if(Method<GetDuration>(reader,12)(reader,MediaSource,ref Duration,out duration)>=0) {
                    if(duration.type==21 || duration.type==20) clip.Total=(int)Math.Min(int.MaxValue,duration.value/10000);
                    PropVariantClear(ref duration);
                }
                if(clip.Total>0 && from>=clip.Total) throw new InvalidDataException("Wybierz początek przed końcem filmu.");
                Check(MFCreateMediaType(out type));
                var set=Method<SetGuid>(type,24);
                Check(set(type,ref Major,ref VideoType)); Check(set(type,ref Subtype,ref RGB32));
                Check(Method<SetFormat>(reader,7)(reader,VideoStream,IntPtr.Zero,type));
                Check(Method<GetFormat>(reader,6)(reader,VideoStream,out fmt));
                Check(Method<GetLong>(fmt,8)(fmt,ref Size,out long size));
                int w=(int)(size>>32), h=(int)size, paddedH=h;
                Clip.Guard(w,h);
                if(Method<GetUInt>(fmt,7)(fmt,ref Pitch,out int stride)<0 || stride==0) stride=-(w*4);
                if(Math.Abs((long)stride)<4*w || Math.Abs((long)stride)>4L*w+65536) throw new InvalidDataException("Nieobsługiwany rozmiar wiersza wideo.");
                bool turn=rotation==90 || rotation==270;
                clip.Width=turn?h:w; clip.Height=turn?w:h;
                if(from>0) {
                    var g=Guid.Empty;
                    var pos=new Variant { type=20, value=Math.Max(0,from-250)*10000L };
                    Check(Method<Seek>(reader,8)(reader,ref g,ref pos));
                }
                int range=clip.Total>0 ? Math.Min(Clip.Limit,clip.Total-from) : Clip.Limit;
                int expected=Math.Max(1,(int)Math.Ceiling(range*.03));
                var next=Method<Next>(reader,9);
                double nextTime=0;
                int last=0;
                for(int attempts=0;attempts<15000;attempts++) {
                    token.ThrowIfCancellationRequested();
                    int hr=next(reader,VideoStream,0,out int index,out int flags,out long stamp,out IntPtr sample);
                    try {
                        Check(hr);
                        if((flags&1)!=0) throw new InvalidDataException("Windows nie odczytał tego strumienia wideo.");
                        if((flags&2)!=0) break;
                        if((flags&32)!=0) {
                            Release(fmt); fmt=IntPtr.Zero;
                            Check(Method<GetFormat>(reader,6)(reader,VideoStream,out fmt));
                            Check(Method<GetLong>(fmt,8)(fmt,ref Size,out long updated));
                            int codedW=(int)(updated>>32);
                            paddedH=(int)updated;
                            if(codedW<w || codedW>w+255 || paddedH<h || paddedH>h+255) throw new InvalidDataException("Film zmienia rozdzielczość w trakcie odtwarzania.");
                            stride=Method<GetUInt>(fmt,7)(fmt,ref Pitch,out int value)>=0 && value!=0 ? value : -codedW*4;
                            if(Math.Abs((long)stride)<4*w || Math.Abs((long)stride)>4L*w+65536) throw new InvalidDataException("Błędny format wideo.");
                        }
                        if(sample==IntPtr.Zero) continue;
                        double ms=stamp/10000.0-from;
                        if(ms>=range-0.01) break;
                        if(ms< -0.5) {
                            if(ms < -300 || (clip.Frames.Count>0 && clip.Times[clip.Times.Count-1]!=0)) continue;
                        } else {
                            if(oneFrame && clip.Frames.Count>0 && ms>0.5) break;
                            if(ms+0.5<nextTime) continue;
                        }
                        int local=Math.Max(0,(int)Math.Round(ms));
                        IntPtr buffer=IntPtr.Zero;
                        try {
                            Check(Method<ToBuffer>(sample,41)(sample,out buffer));
                            Check(Method<Lock>(buffer,3)(buffer,out IntPtr data,out int max,out int len));
                            try {
                                if((long)Math.Abs(stride)*(paddedH-1)+w*4>len) throw new InvalidDataException("Niepełna klatka wideo.");
                                var top=stride<0 ? IntPtr.Add(data,Math.Abs(stride)*(paddedH-1)) : data;
                                using(var input=new Bitmap(w,h,stride,PixelFormat.Format32bppRgb,top)) {
                                    var bmp=Clip.Fit(input,oneFrame?100:expected);
                                    if(rotation==90) bmp.RotateFlip(RotateFlipType.Rotate90FlipNone);
                                    if(rotation==180) bmp.RotateFlip(RotateFlipType.Rotate180FlipNone);
                                    if(rotation==270) bmp.RotateFlip(RotateFlipType.Rotate270FlipNone);
                                    if(local==0 && clip.Frames.Count==1) {
                                        clip.Frames[0].Dispose();
                                        clip.Frames[0]=bmp;
                                    } else clip.Add(bmp,local);
                                }
                            } finally {Method<Unlock>(buffer,4)(buffer);}
                        } finally { Release(buffer); }
                        if(ms< -0.5) continue;
                        if(oneFrame) break;
                        last=local;
                        nextTime=(Math.Floor((ms+0.5)*.03)+1)*1000.0/30;
                        progress(local*100/range);
                    } finally { Release(sample); }
                }
                if(clip.Frames.Count==0) throw new InvalidDataException("Brak klatek w wybranym fragmencie. Wybierz wcześniejszy początek.");
                clip.Length=clip.Total>0 ? range : Math.Min(range,last+33);
                if(clip.Total<=0) clip.Total=from+clip.Length;
            } finally {Release(native); Release(fmt); Release(type); Release(reader); Release(attrs); MFShutdown();}
        }
    }
}
