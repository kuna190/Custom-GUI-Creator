using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Kadr {
    internal sealed class Settings {
        public int Mode, Theme, Scale=2, Fps=15, Start, End, Dim=8, Shade=44;
        public double Zoom=1, X, Y, Speed=1;
        public bool Pixel, Still;
        public GuiLayout Gui=GuiLayout.Inventory;
        public bool KeepCraft, TitleBg=true;
        public bool Routed=>Gui.ChestRows>0 || (Gui==GuiLayout.Inventory && KeepCraft);
        public string Key=>KeepCraft && Gui==GuiLayout.Inventory ? "inventory_keep" : Gui.Id;
        public Settings Copy()=> (Settings)MemberwiseClone();
    }
    internal sealed class Plan {
        public readonly int Width,Height,Count,Duration,Columns,Rows,Limit,Range,Start,Scale;
        public int Capacity=>Columns*Rows;
        public int Pages=>(Count+Capacity-1)/Capacity;
        public bool Motion=>Count>1;
        public readonly bool Limited;
        public double ActualFps=>Count*1000.0/Duration;
        public int PageRows(int page)=>Math.Min(Rows,(Count-page*Capacity+Columns-1)/Columns);
        public int FrameTime(int index) => Start+(int)((long)index*Range/Count);
        public int FrameAt(double ms) => Math.Min(Count-1,Math.Max(0,(int)(ms*Count/Duration)));
        public double TextureMb=>((Pages-1)*Capacity+PageRows(Pages-1)*Columns)*(Width*Height*4.0*Scale*Scale)/(1024*1024);
        public Plan(Clip clip,Settings s) {
            Scale=s.Scale;Width=s.Gui.Width;Height=s.Gui.Height;
            Start=Math.Min(Math.Max(0,s.Start),clip.Length-1);
            Range=Math.Max(1,Math.Min(clip.Length,s.End>0?s.End:clip.Length)-Start);
            Duration=Math.Max(20,(int)Math.Round(Range/s.Speed));
            int requested=clip.Motion && !s.Still ? Math.Max(2,(int)Math.Round(Duration*s.Fps/1000.0)) : 1;
            // Keep GPU usage bounded. Timing stays the same when frames have to be sampled less often.
            Limit=Math.Min(720,(int)(94L*1024*1024/(176L*166*4*Scale*Scale)));
            Count=Math.Min(Limit,requested);
            Limited=Count<requested;
            Columns=Math.Min((int)Math.Ceiling(Math.Sqrt(Count)),2048/(Width*Scale));
            Rows=Math.Min((Count+Columns-1)/Columns,2048/(Height*Scale));
            if(Pages>48 || Columns<1 || Rows<1) throw new InvalidOperationException("Wybierz krótszą animację.");
        }
    }

    internal static class Render {
        static readonly Color[] Colors={ Color.FromArgb(190,166,255),Color.FromArgb(101,235,229),Color.FromArgb(239,243,255),Color.FromArgb(255,171,199),Color.FromArgb(255,197,108) };
        public static Color Accent(int theme)=>Colors[theme];
        // Layout is in GUI units. Both the live preview and every PNG use this method.
        public static Bitmap Make(Bitmap input,Settings s,int scale,bool full=false,bool preview=false) {
            var spec=s.Gui;
            var result=new Bitmap((full?spec.CanvasW:spec.Width)*scale,(full?spec.CanvasH:spec.Height)*scale,PixelFormat.Format32bppPArgb);
            using(var g=Graphics.FromImage(result)) {
                if(full) g.TranslateTransform(spec.U*scale,spec.V*scale);
                Draw(g,input,s,scale,preview);
                if(preview && spec==GuiLayout.Inventory) PreviewOnly(g,scale,s.KeepCraft);
                if(preview && spec!=GuiLayout.Inventory && spec.Id!="book" && spec.Id!="demo_background" && spec.Id!="creative_search") {
                    using(var f=new Font("Segoe UI",8.5f*scale,FontStyle.Bold,GraphicsUnit.Pixel)) {
                        int n=0;
                        foreach(var r in spec.Labels) {
                            string caption=n++==0?spec.Title.Split('·')[0].Trim():"Ekwipunek";
                            if(spec.ChestRows==6 && n==1)caption="Duża skrzynia";
                            if(spec.Id=="recipe_book")caption="Szukaj…";
                            g.DrawString(caption,f,Brushes.DarkSlateGray,new RectangleF((r.X+1)*scale,r.Y*scale,(r.Width-2)*scale,r.Height*scale),StringFormat.GenericTypographic);
                        }
                    }
                }
            }
            return result;
        }
        static void Draw(Graphics g,Bitmap input,Settings s,int scale,bool preview) {
            int width=s.Gui.Width,height=s.Gui.Height;
            int w=width*scale,h=height*scale;
            var bounds=new Rectangle(0,0,w,h);
            g.SetClip(bounds);
            using(var b=new SolidBrush(Color.FromArgb(20,18,36))) g.FillRectangle(b,bounds);
            double fw=(double)w/input.Width,fh=(double)h/input.Height;
            if(s.Mode==0) fw=fh=Math.Max(fw,fh);
            if(s.Mode==1) fw=fh=Math.Min(fw,fh);
            int iw=Math.Max(1,(int)Math.Round(input.Width*fw*s.Zoom));
            int ih=Math.Max(1,(int)Math.Round(input.Height*fh*s.Zoom));
            int x=(int)Math.Round((w-iw)/2.0+s.X*w), y=(int)Math.Round((h-ih)/2.0+s.Y*h);
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.InterpolationMode=s.Pixel?InterpolationMode.NearestNeighbor:InterpolationMode.HighQualityBicubic;
            using(var attr=new ImageAttributes()) {
                attr.SetWrapMode(WrapMode.TileFlipXY);
                g.DrawImage(input,new Rectangle(x,y,iw,ih),0,0,input.Width,input.Height,GraphicsUnit.Pixel,attr);
            }
            g.PixelOffsetMode=PixelOffsetMode.Default;
            g.SmoothingMode=SmoothingMode.None;
            var c=Colors[s.Theme];
            void Rect(Color color,int a,int b,int width,int height) {
                using(var brush=new SolidBrush(color)) g.FillRectangle(brush,a*scale,b*scale,width*scale,height*scale);
            }
            if(s.Dim>0) Rect(Color.FromArgb(s.Dim*255/100,4,4,16),0,0,width,height);
            Color line=Color.FromArgb(155,c), ink=Color.FromArgb(218,12,10,26), tint=Color.FromArgb(s.Shade*255/100,9,8,24);
            void Outline(int a,int b,int width,int height,Color col,int thickness) {
                using(var brush=new SolidBrush(col)) {
                    g.FillRectangle(brush,a*scale,b*scale,width*scale,thickness);
                    g.FillRectangle(brush,a*scale,b*scale+height*scale-thickness,width*scale,thickness);
                    g.FillRectangle(brush,a*scale,b*scale+thickness,thickness,height*scale-2*thickness);
                    g.FillRectangle(brush,a*scale+width*scale-thickness,b*scale+thickness,thickness,height*scale-2*thickness);
                }
            }
            void Slot(int a,int b,int size=18) {
                Rect(tint,a,b,size,size);
                Outline(a,b,size,size,Color.FromArgb(150,10,9,25),scale);
                Outline(a,b,size,size,line,Math.Max(1,scale/2));
            }
            Outline(0,0,width,height,ink,2*scale);
            Outline(1,1,width-2,height-2,Color.FromArgb(226,c),scale);
            if(s.Gui!=GuiLayout.Inventory) {
                foreach(var r in s.Gui.Panes) {
                    Rect(Color.FromArgb(128,12,11,26),r.X,r.Y,r.Width,r.Height);
                    Outline(r.X,r.Y,r.Width,r.Height,Color.FromArgb(140,c),Math.Max(1,scale/2));
                }
                if(s.TitleBg)foreach(var r in s.Gui.Labels) Rect(Color.FromArgb(187,231,228,250),r.X,r.Y,r.Width,r.Height);
                foreach(var r in s.Gui.Slots) Slot(r.X,r.Y,r.Width);
                if(s.Gui.Id=="advancements"){
                    g.CompositingMode=CompositingMode.SourceCopy;
                    Rect(Color.Transparent,9,18,234,113);
                    g.CompositingMode=CompositingMode.SourceOver;
                }
            } else {
            for(int i=0;i<4;i++) Slot(7,7+18*i);
            Slot(76,61);
            for(int j=0;j<4;j++) for(int i=0;i<9;i++) Slot(7+18*i,(j==3?141:83+j*18));
            if(s.KeepCraft) {
                // In the game the client draws this region from the pack underneath the exported ZIP.
                if(!preview) {
                    g.CompositingMode=CompositingMode.SourceCopy;
                    Rect(Color.Transparent,94,3,80,56);
                    g.CompositingMode=CompositingMode.SourceOver;
                } else {
                Rect(Color.FromArgb(207,205,212),94,3,80,56);
                for(int j=0;j<2;j++) for(int i=0;i<2;i++) {
                    int a=97+i*18,b=17+j*18;
                    Rect(Color.Gray,a,b,18,18);Outline(a,b,18,18,Color.Silver,scale);
                }
                Rect(Color.Gray,149,23,24,24);
                }
            } else {
                for(int j=0;j<2;j++) for(int i=0;i<2;i++) Slot(97+18*i,17+18*j);
                Slot(149,23,26);
                if(s.TitleBg){
                    Rect(Color.FromArgb(210,238,235,251),95,4,74,12);
                    Rect(c,94,4,1,12);
                }
                Rect(Color.FromArgb(200,c),135,34,11,3);
                for(int i=0;i<5;i++) Rect(c,141+i,30+i,1,11-2*i);
            }
            }
            for(int i=0;i<4;i++) {
                int a=(i%2==0?0:width-2),b=(i<2?0:height-2);
                g.CompositingMode=CompositingMode.SourceCopy;
                Rect(Color.Transparent,a,b,2,2);
                g.CompositingMode=CompositingMode.SourceOver;
                Rect(ink,a==0?2:width-3,b,1,2);
                Rect(ink,a,b==0?2:height-3,2,1);
            }
            g.ResetClip();
        }
        // Preview hints only. In game these are drawn by the game and equipped items.
        static void PreviewOnly(Graphics g,int scale,bool keepCraft) {
            void Block(int x,int y,int w,int h,Color c) {
                using(var brush=new SolidBrush(c)) g.FillRectangle(brush,x*scale,y*scale,w*scale,h*scale);
            }
            Color edge=Color.FromArgb(11,14,32), body=Color.FromArgb(55,51,95), hi=Color.FromArgb(124,101,194);
            Color glow=Color.FromArgb(134,248,255), soft=Color.FromArgb(161,208,223,248);
            Block(42,21,19,17,edge); Block(43,22,17,15,body);
            Block(44,23,15,3,hi); Block(44,29,15,6,edge);
            Block(46,30,3,2,glow); Block(54,30,3,2,glow);
            Block(37,38,29,21,edge); Block(38,39,6,16,hi); Block(59,39,6,16,hi);
            Block(45,39,13,19,body); Block(46,40,11,2,glow); Block(49,42,5,4,hi);
            Block(44,58,15,18,edge); Block(45,59,6,13,body); Block(52,59,6,13,body);
            Block(44,72,7,2,hi); Block(52,72,7,2,hi);
            Block(10,11,12,4,soft); Block(10,15,3,5,soft); Block(19,15,3,5,soft);
            Block(9,29,4,5,soft); Block(19,29,4,5,soft); Block(12,31,8,8,soft);
            Block(11,47,10,4,soft); Block(11,51,4,6,soft); Block(17,51,4,6,soft);
            Block(10,66,4,6,soft); Block(18,66,4,6,soft); Block(9,71,6,3,soft); Block(17,71,6,3,soft);
            Block(80,65,10,8,soft); Block(82,73,6,2,soft);
            if(keepCraft) return;
            Block(101,62,18,16,edge); Block(102,63,16,14,Color.FromArgb(68,162,94));
            Block(104,66,5,8,Color.WhiteSmoke); Block(110,66,5,8,Color.WhiteSmoke);
            using(var f=new Font("Segoe UI",8.6f*scale,FontStyle.Bold,GraphicsUnit.Pixel))
                g.DrawString("Tworzenie",f,Brushes.DarkSlateGray,96*scale,4*scale);
        }
    }
}
