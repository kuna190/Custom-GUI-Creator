using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
class IconGen {
    static byte[] Draw(int size) {
        using(var b=new Bitmap(size,size))
        using(var g=Graphics.FromImage(b))
        using(var data=new MemoryStream()) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.ScaleTransform(size/64f,size/64f);
            using(var path=new GraphicsPath()) {
                path.AddArc(2,2,28,28,180,90); path.AddArc(34,2,28,28,270,90);
                path.AddArc(34,34,28,28,0,90); path.AddArc(2,34,28,28,90,90); path.CloseFigure();
                using(var grad=new LinearGradientBrush(new Point(2,2),new Point(55,64),Color.FromArgb(153,111,255),Color.FromArgb(80,61,216)))
                    g.FillPath(grad,path);
            }
            using(var pen=new Pen(Color.FromArgb(184,255,238),4)) g.DrawLines(pen,new[]{new Point(13,38),new Point(32,49),new Point(51,38)});
            g.FillPolygon(Brushes.White,new[]{new Point(11,26),new Point(32,14),new Point(53,26),new Point(32,38)});
            using(var violet=new SolidBrush(Color.FromArgb(96,65,215)))
                g.FillPolygon(violet,new[]{new Point(28,21),new Point(28,31),new Point(38,26)});
            b.Save(data,ImageFormat.Png);return data.ToArray();
        }
    }
    static void Main(string[] args) {
        int[] sizes={16,24,32,48,64,128,256};
        byte[][] data=Array.ConvertAll(sizes,Draw);
        using(var f=new BinaryWriter(File.Create(args[0]))) {
            f.Write((short)0);f.Write((short)1);f.Write((short)sizes.Length);
            int start=6+16*sizes.Length;
            for(int i=0;i<sizes.Length;i++) {
                f.Write((byte)sizes[i]); f.Write((byte)sizes[i]);f.Write((short)0);f.Write((short)1);f.Write((short)32);
                f.Write(data[i].Length);f.Write(start);start+=data[i].Length;
            }
            foreach(var bytes in data) f.Write(bytes);
        }
    }
}
