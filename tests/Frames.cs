using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Rift;

internal static class Frames {
    const int W=640,H=360;
    static byte[] Frame(Art art,double time,bool header) {
        var v=new DrawingVisual();
        using(var c=v.RenderOpen()){
            var box=new Rect(0,0,W,H);
            if(header)Cinema.World(c,art,box,time,280,W*.5,H*.48,1,.7,-.4,true);
            else Cinema.Intro(c,art,box,time);
        }
        var b=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
        b.Render(v);
        var pix=new byte[W*H*4];
        b.CopyPixels(pix,W*4,0);
        return pix;
    }
    static double Opacity(byte[] image) {
        long total=0;
        for(int i=3;i<image.Length;i+=4)total+=image[i];
        return total/(W*H*255.0);
    }
    static double Changed(byte[] a,byte[] b) {
        double n=0;
        for(int i=0;i<a.Length;i+=4) {
            if(Math.Abs(a[i]-b[i])+Math.Abs(a[i+1]-b[i+1])+Math.Abs(a[i+2]-b[i+2])>48)n++;
        }
        return n/(W*H);
    }
    internal static void Run(string root,Action<bool,string> check) {
        foreach(Host h in new[]{Host.Frost,Host.Tide,Host.Orbit}) {
            var theme=new Art(h,Path.Combine(root,"media"));
            var start=Frame(theme,.13,false);
            var middle=Frame(theme,.48,false);
            var open=Frame(theme,1.14,false);
            check(Opacity(start)>.99 && Opacity(open)>.99,h+" opening coverage");
            check(Changed(start,middle)>.045 && Changed(middle,open)>.10,h+" moving reveal");
            check(Opacity(Frame(theme,1.80,false))<.12,h+" fades out");
            check(Opacity(Frame(theme,Cinema.Duration,false))==0,h+" clears after animation");
            var home=Frame(theme,.3,true);
            check(Changed(home,Frame(theme,2.7,true))>.03,h+" idle motion");
            check(home[3]<16 && home[(W*H/2+W/2)*4+3]>245,h+" feathered header");
        }
    }
}
