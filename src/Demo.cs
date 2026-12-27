using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Kadr {
    internal static class Demo {
        const int W=440,H=415;
        static Color C(int rgb)=>Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);
        static void Pines(Graphics g,Random r,int floor,int offset,int width) {
            using(var dark=new SolidBrush(C(0x12112E))) {
                int x=offset;
                while(x<offset+width) {
                    int h=r.Next(23,85)+Math.Max(0,40-Math.Min(W-x,x));
                    g.FillRectangle(dark,x-1,floor-h,3,h+7);
                    for(int i=0;i<5;i++){
                        int y=floor-h+i*h/7, half=(int)((i+2)*h/32.0);
                        g.FillPolygon(dark,new[]{new Point(x,y-5),new Point(x+half,y+h/3),new Point(x-half,y+h/3)});
                    }
                    x+=r.Next(6,19);
                }
            }
        }
        static Bitmap Scenery() {
            var b=new Bitmap(W,H,PixelFormat.Format32bppPArgb);
            var r=new Random(1228);
            using(var g=Graphics.FromImage(b)) {
                using(var sky=new LinearGradientBrush(new Point(0,0),new Point(0,258),C(0x151347),C(0xFF91B7))){
                    sky.InterpolationColors=new ColorBlend{ Colors=new[]{C(0x11103A),C(0x37379B),C(0x8859CC),C(0xFA96BE),C(0xFFD093)},Positions=new[]{0f,.26f,.56f,.83f,1f} };
                    g.FillRectangle(sky,0,0,W,258);
                }
                for(int i=0;i<105;i++) {
                    int x=r.Next(W),y=r.Next(215);
                    using(var dot=new SolidBrush(Color.FromArgb(r.Next(60,200),Color.White))) g.FillRectangle(dot,x,y,1+r.Next(2),1);
                }
                g.SmoothingMode=SmoothingMode.AntiAlias;
                for(int i=92;i>=39;i--) using(var glow=new SolidBrush(Color.FromArgb(4,255,210,249))) g.FillEllipse(glow,208-i,107-i,2*i,2*i);
                using(var moon=new LinearGradientBrush(new Point(208,65),new Point(208,149),C(0xFFFFF3),C(0xFFD5E3))) g.FillEllipse(moon,169,68,78,78);
                using(var clouds=new SolidBrush(Color.FromArgb(95,249,170,221))) {
                    for(int i=0;i<25;i++){
                        int x=r.Next(-60,W),y=r.Next(120,195);
                        g.FillRectangle(clouds,x,y,r.Next(25,114),r.Next(1,4));
                    }
                }
                int[] layers={0xA664B8,0x714AAB,0x413882,0x26245D};
                for(int layer=0;layer<4;layer++) {
                    using(var brush=new SolidBrush(C(layers[layer]))) {
                        var pts=new Point[47];
                        for(int i=0;i<45;i++) {
                            int x=i*10;
                            double y=174+layer*20 + Math.Sin(x*.034+layer)*12+Math.Sin(x*.079-layer)*6-Math.Abs(x-217)*.20+r.Next(-5,5);
                            pts[i]=new Point(x,(int)y);
                        }
                        pts[45]=new Point(W,255);pts[46]=new Point(0,255);g.FillPolygon(brush,pts);
                    }
                }
                using(var lake=new LinearGradientBrush(new Point(0,244),new Point(0,H),C(0xD678CA),C(0x130E3A)))g.FillRectangle(lake,0,244,W,H-244);
                for(int i=0;i<400;i++) {
                    int x=r.Next(W),y=r.Next(244,H);
                    using(var ink=new SolidBrush(Color.FromArgb(r.Next(12,86),Math.Abs(x-208)<50?C(0xFFDAEE):C(0x413690))))
                        g.FillRectangle(ink,x,y,r.Next(4,54),1);
                }
                Pines(g,r,249,-7,122);Pines(g,r,248,316,132);
                using(var bank=new SolidBrush(C(0x12112E))) {
                    g.FillPolygon(bank,new[]{new Point(0,209),new Point(165,253),new Point(0,261)});
                    g.FillPolygon(bank,new[]{new Point(W,212),new Point(280,249),new Point(W,256)});
                }
                Pines(g,r,420,-5,83);Pines(g,r,420,346,107);
            }
            return b;
        }
        public static Clip Create() {
            var clip=new Clip {Name="Księżyc nad jeziorem",IsDemo=true,Width=W,Height=H,Total=4000,Length=4000};
            using(var bg=Scenery()) {
                for(int k=0;k<60;k++) {
                    var r=new Random(17);
                    var frame=(Bitmap)bg.Clone();
                    using(var g=Graphics.FromImage(frame)) {
                        double phase=k*Math.PI/30;
                        for(int i=0;i<40;i++) {
                            int x=r.Next(8,W-8),y=r.Next(6,168);
                            double t=.5+.5*Math.Sin(phase*(1+i%3)+i*2.7);
                            int d=(int)(t*t*t*4);
                            using(var star=new SolidBrush(Color.FromArgb(50+(int)(204*t),255,251,253))) {
                                g.FillRectangle(star,x-d,y,2*d+1,1);g.FillRectangle(star,x,y-d,1,2*d+1);
                            }
                        }
                        for(int i=0;i<55;i++) {
                            int x=r.Next(-42,45),y=r.Next(247,402);
                            int a=(int)(60+56*Math.Sin(i+2*phase));
                            using(var light=new SolidBrush(Color.FromArgb(a,255,222,242))) g.FillRectangle(light,206+x+(int)(Math.Sin(i*2.0+phase)*12),y,r.Next(2,26),2);
                        }
                        for(int i=0;i<26;i++) {
                            int x=r.Next(W),y=r.Next(167,407);
                            int dx=(int)(12*Math.Cos(phase+i)),dy=(int)(19*Math.Sin(phase+i));
                            using(var spark=new SolidBrush(Color.FromArgb(158,174,255,250)))g.FillRectangle(spark,x+dx,y+dy,2,2);
                        }
                    }
                    clip.Add(frame,(int)Math.Round(k*4000.0/60));
                }
            }
            return clip;
        }
    }
}
