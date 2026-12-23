// Offline material baker run by road-materials.ps1 on Windows.
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.IO;

public static class RoadBaker
{
    const int N=2048;
    static double Noise(int x,int y,int period)
    {
        unchecked {
            uint h=(uint)((x&(period-1))*1237417+(y&(period-1))*514229);
            h^=h>>16; h*=0x7feb352d; h^=h>>15; h*=0x846ca68b; h^=h>>16;
            return h/4294967296.0;
        }
    }
    static byte Encode(double h){return (byte)Math.Max(4,Math.Min(252,Math.Round(h*31)*8+4));}
    public static void Bake(string output)
    {
        // One 4 m repeat. R fine asphalt, G coarse, B offset stone blocks, A gravel.
        using(var map=new Bitmap(N,N,PixelFormat.Format32bppArgb)){
            byte[] data=new byte[N*N*4];
            for(int y=0;y<N;y++) for(int x=0;x<N;x++){
                int k=4*(y*N+x);
                double sand=Noise(x,y,N), stone=Noise(x/4,y/4,N/4), grit=Noise(x/8,y/8,N/8);
                int u=x+(y/64%2)*64;
                double border=Math.Min(Math.Min(u%128,127-u%128),Math.Min(y%64,63-y%64));
                double bevel=Math.Max(0,Math.Min(1,(border+2*stone-1)/5.5));
                data[k+2]=Encode(.33+.25*sand+.09*stone);
                data[k+1]=Encode(.14+.35*sand+.29*stone+.21*grit);
                data[k]=Encode(.04+.09*sand+bevel*(.36+.23*Noise(u/128,y/64,32)+.12*grit));
                double d=4, height=.1;
                for(int j=y/16-1;j<=y/16+1;j++) for(int i=x/16-1;i<=x/16+1;i++){
                    double dx=x/16.0-i-.1-.8*Noise(i,j,128);
                    double dy=y/16.0-j-.1-.8*Noise(i+19,j,128);
                    double r=dx*dx+dy*dy;
                    if(r<d){d=r;height=.41+.4*Noise(i,j+13,128);}
                }
                data[k+3]=Encode(.08+.21*sand+height*Math.Max(0,1-2.7*d));
            }
            var b=map.LockBits(new Rectangle(0,0,N,N),ImageLockMode.WriteOnly,map.PixelFormat);
            Marshal.Copy(data,0,b.Scan0,data.Length); map.UnlockBits(b);
            map.Save(Path.Combine(output,"road_relief.png"),ImageFormat.Png);
        }
        // Mirrored edge inlay, 2048 pixels in the longitudinal direction.
        using(var map=new Bitmap(512,N,PixelFormat.Format24bppRgb))
        using(var g=Graphics.FromImage(map))
        using(var pen=new Pen(Color.White,3)){
            g.Clear(Color.Black); g.SmoothingMode=SmoothingMode.AntiAlias;
            var random=new Random(16);
            for(int band=0;band<4;band++) for(int lane=0;lane<12;lane++){
                int x=28+lane*38,y=band*512+random.Next(24,128);
                int end=band*512+random.Next(350,480);
                int shift=band%2==0?22:-22;
                int bend=band*512+195+(band%2==0?-1:1)*lane*4;
                pen.Width=lane%4==0?5:2;
                g.DrawLines(pen,new[]{new Point(x,y),new Point(x,bend),new Point(x+shift,bend+22),new Point(x+shift,end)});
                g.DrawEllipse(pen,x-7,y-14,14,14);
                g.FillEllipse(Brushes.White,x+shift-6,end-6,12,12);
            }
            map.Save(Path.Combine(output,"road_traces.png"),ImageFormat.Png);
        }
    }
}
