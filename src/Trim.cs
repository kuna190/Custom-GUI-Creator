using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing=System.Drawing;
using Imaging=System.Drawing.Imaging;

namespace Kadr {
    internal sealed partial class Studio {
        bool cutting,cutWasPlaying,cutSync;
        int markA,markB,dragA,dragB;
        double dragStart;
        CancellationTokenSource frameJob;
        readonly SemaphoreSlim decoder=new SemaphoreSlim(1,1);
        int Head=>Math.Max(0,Math.Min(clip.Total,(int)Math.Round(Slide("SourceSeek").Value)));
        int MinLen=>Math.Min(clip.Total,40);
        static string Stamp(int ms) {
            var t=TimeSpan.FromMilliseconds(Math.Max(0,ms));
            return ((int)t.TotalMinutes).ToString("00")+":"+t.Seconds.ToString("00")+","+t.Milliseconds.ToString("000");
        }
        void SetupTrim() {
            Btn("Cut").Click+=(o,e)=>BeginCut();
            Btn("CutCancel").Click+=(o,e)=>CloseCut();
            Btn("CutOK").Click+=async(o,e)=>await CommitCut();
            Btn("StepForward").Click+=(o,e)=>MoveHead(Head+100);
            Btn("StepBack").Click+=(o,e)=>MoveHead(Head-100);
            Btn("InHere").Click+=(o,e)=>MarkStart(Head);
            Btn("OutHere").Click+=(o,e)=>MarkEnd(Head);
            Btn("CutReset").Click+=(o,e)=>{
                markA=0;markB=Math.Min(clip.Total,Clip.Limit);
                RefreshMarks();MoveHead(0);
            };
            Slide("SourceSeek").ValueChanged+=(o,e)=>{if(cutting && !cutSync) ShowFrame();};
            Get<Canvas>("CutTrack").SizeChanged+=(o,e)=>{if(cutting) PaintMarks();};
            foreach(string id in new[]{"CutLeft","CutRight","CutRange"}) {
                var grip=Get<Thumb>(id);
                grip.DragStarted+=(o,e)=>{
                    dragStart=Mouse.GetPosition(Get<Canvas>("CutTrack")).X;dragA=markA;dragB=markB;
                };
                grip.DragDelta+=(o,e)=>{
                    var track=Get<Canvas>("CutTrack");
                    int dt=(int)Math.Round(Clamp((Mouse.GetPosition(track).X-dragStart)/Math.Max(1,track.ActualWidth),-1,1)*clip.Total);
                    if(id=="CutLeft") {
                        markA=(int)Clamp((double)dragA+dt,Math.Max(0,markB-Clip.Limit),markB-MinLen);
                        RefreshMarks(); MoveHead(markA);
                    } else if(id=="CutRight") {
                        markB=(int)Clamp((double)dragB+dt,markA+MinLen,Math.Min((double)clip.Total,(double)markA+Clip.Limit));
                        RefreshMarks(); MoveHead(markB);
                    } else {
                        int len=dragB-dragA;
                        markA=(int)Clamp((double)dragA+dt,0,clip.Total-len);
                        markB=markA+len;
                        RefreshMarks();MoveHead(markA);
                    }
                };
            }
            foreach(string key in new[]{"CutFrom","CutTo"}) {
                Box(key).TextChanged+=(o,e)=>{
                    if(!cutting || cutSync) return;
                    if(ReadMarks()) {PaintMarks(); MoveHead(key=="CutFrom"?markA:markB);}
                };
            }
        }
        void CutKey(KeyEventArgs e) {
            if(e.Key==Key.Escape){CloseCut(); e.Handled=true;return;}
            if(e.Key==Key.Enter){e.Handled=true;Btn("CutOK").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));return;}
            if(Keyboard.FocusedElement is TextBox) return;
            if(e.Key==Key.I) MarkStart(Head);
            else if(e.Key==Key.O) MarkEnd(Head);
            else if(e.Key==Key.Left) MoveHead(Head-(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?1000:100));
            else if(e.Key==Key.Right) MoveHead(Head+(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift)?1000:100));
            else return;
            e.Handled=true;
        }
        void BeginCut() {
            if(Busy || cutting || Btn("Cut").Visibility!=Visibility.Visible) return;
            cutWasPlaying=playing;
            playing=false;cutting=true;hold=false;
            Get<Grid>("Work").IsEnabled=false;
            Get<Border>("CutLayer").Visibility=Visibility.Visible;
            markA=clip.Offset+settings.Start;markB=clip.Offset+settings.End;
            int first=Math.Min(markB,markA+(int)Math.Round(position*settings.Speed));
            cutSync=true;
            Slide("SourceSeek").Maximum=clip.Total;
            Slide("SourceSeek").Value=first;
            cutSync=false;
            Text("CutInfo").Text=clip.Name;
            RefreshMarks();ShowFrame();Slide("SourceSeek").Focus();
        }
        bool ReadMarks(){
            bool ok=Milliseconds("CutFrom",out int a);
            ok=Milliseconds("CutTo",out int b) && ok;
            ok=ok && b<=clip.Total && b-a>=MinLen && b-a<=Clip.Limit;
            if(ok) {markA=a;markB=b;}
            Btn("CutOK").IsEnabled=ok;
            Text("CutTip").Text=ok?"Przeciągnij zielone uchwyty lub przesuń cały wycinek.":"Podaj poprawny zakres do 12 s w granicach filmu.";
            Text("CutTip").Foreground=Brush(ok?"#AEB3CD":"#FFC188");
            return ok;
        }
        void CloseCut() {
            if(!cutting) return;
            cutting=false;CancelFrame();
            Get<Image>("CutPreview").Source=null;
            Get<Border>("CutLayer").Visibility=Visibility.Collapsed;
            Get<Grid>("Work").IsEnabled=true;
            playing=cutWasPlaying;clock.Restart();
            Btn("Cut").Focus();
        }
        async Task CommitCut() {
            if(!cutting || Busy || !ReadMarks()) return;
            int a=markA,b=markB;
            CloseCut();
            Box("From").Text=Seconds(a);Box("To").Text=Seconds(b);
            if(await ApplyTrim()){
                position=0;playing=clip.Motion && !settings.Still;
                clock.Restart();Draw(true);
            } else {
                Box("From").Text=Seconds(clip.Offset+settings.Start);Box("To").Text=Seconds(clip.Offset+settings.End);
            }
        }
        void MoveHead(int ms) {
            int target=(int)Clamp(ms,0,clip.Total);
            Slide("SourceSeek").Value=target;
        }
        void MarkStart(int t) {
            markA=(int)Clamp(t,0,clip.Total-MinLen);
            if(markB-markA<MinLen || markB-markA>Clip.Limit) markB=markA+Math.Min(Clip.Limit,clip.Total-markA);
            RefreshMarks();
        }
        void MarkEnd(int t) {
            markB=(int)Clamp(t,MinLen,clip.Total);
            if(markB-markA<MinLen || markB-markA>Clip.Limit) markA=Math.Max(0,markB-Clip.Limit);
            RefreshMarks();
        }
        void RefreshMarks() {
            cutSync=true;
            Box("CutFrom").Text=Seconds(markA);
            Box("CutTo").Text=Seconds(markB);
            cutSync=false;
            ReadMarks();PaintMarks();
        }
        void PaintMarks(){
            double width=Math.Max(1,Get<Canvas>("CutTrack").ActualWidth);
            double f=width/Math.Max(1,clip.Total);
            var range=Get<Thumb>("CutRange");
            Get<Border>("TrackBg").Width=width;
            Canvas.SetLeft(range,markA*f);range.Width=Math.Max(1,(markB-markA)*f);
            Canvas.SetLeft(Get<Thumb>("CutLeft"),markA*f-13);
            Canvas.SetLeft(Get<Thumb>("CutRight"),markB*f);
            Canvas.SetLeft(Get<Border>("Indicator"),Head*f-1);
            Text("CutLength").Text="Wycinek  "+Time(markB-markA)+"  /  12 s";
        }
        static BitmapSource Pixels(Drawing.Bitmap bmp) {
            var data=bmp.LockBits(new Drawing.Rectangle(0,0,bmp.Width,bmp.Height),Imaging.ImageLockMode.ReadOnly,Imaging.PixelFormat.Format32bppPArgb);
            try {
                var copy=BitmapSource.Create(bmp.Width,bmp.Height,96,96,PixelFormats.Pbgra32,null,data.Scan0,data.Stride*bmp.Height,data.Stride);
                copy.Freeze(); return copy;
            } finally {bmp.UnlockBits(data);}
        }
        void CancelFrame() {
            var old=frameJob;frameJob=null;old?.Cancel();
        }
        // Preview the cached portion immediately. Other positions require one frame, never the full movie.
        async void ShowFrame() {
            if(!cutting) return;
            CancelFrame();
            int ms=Math.Min(Head,clip.Total-1);
            PaintMarks();
            Text("CutTime").Text=Stamp(Head)+"  /  "+Stamp(clip.Total);
            var preview=Get<Image>("CutPreview");
            var status=Get<Border>("FrameStatus");
            if(ms>=clip.Offset && ms<clip.Offset+clip.Length) {
                status.Visibility=Visibility.Collapsed;
                preview.Source=Pixels(clip.At(ms-clip.Offset));return;
            }
            string path=clip.File;
            var current=frameJob=new CancellationTokenSource();var token=current.Token;
            Text("FrameMessage").Text="Wczytuję klatkę…"; status.Visibility=Visibility.Visible;
            try {
                await Task.Delay(95,token);
                await decoder.WaitAsync(token);
                BitmapSource frame;
                try {
                    frame=await Task.Run(()=>{
                        token.ThrowIfCancellationRequested();
                        using(var source=Clip.Open(path,ms,n=>{},token,true)) return Pixels(source.At(0));
                    },token);
                } finally {decoder.Release();}
                if(cutting && frameJob==current) {
                    preview.Source=frame;status.Visibility=Visibility.Collapsed;
                }
            } catch(OperationCanceledException) {}
            catch(Exception) {
                if(cutting && frameJob==current) {
                    preview.Source=null;Text("FrameMessage").Text="Nie udało się odczytać klatki. Przesuń suwak.";
                    status.Visibility=Visibility.Visible;
                }
            } finally {if(frameJob==current) frameJob=null;current.Dispose();}
        }
    }
}
