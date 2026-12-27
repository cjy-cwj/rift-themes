// Offline preview exporter. Uses the same drawing functions as the installed compositor.
// Only the optional MP4 export needs FFmpeg. No window, account or desktop capture is used.
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Diagnostics;
using System.Globalization;
using Rift;

internal class Showreel {
    const int W=1440,H=810,Fps=36,Length=153;
    static readonly Art[] themes=new Art[3];
    static readonly string[] names={"CODEX","DEEPSEEK HARNESS","ANTIGRAVITY"};
    static readonly CultureInfo culture=CultureInfo.GetCultureInfo("zh-CN");
    static FormattedText Type(string text, double size, Brush ink, bool cn) {
        var font=new Typeface(new FontFamily(cn?"Microsoft YaHei UI":"Segoe UI"),FontStyles.Normal,
                              cn?FontWeights.Bold:FontWeights.SemiBold,FontStretches.Normal);
        return new FormattedText(text,culture,FlowDirection.LeftToRight,font,size,ink,1.0);
    }
    static void Center(DrawingContext c,FormattedText line,double x,double y){
        c.DrawText(line,new Point(x-line.Width*.5,y-line.Height*.5));
    }
    static RenderTargetBitmap PaintFrame(int w,int h,Action<DrawingContext> draw){
        var stage=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(stage,BitmapScalingMode.HighQuality);
        using(DrawingContext c=stage.RenderOpen())draw(c);
        var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        b.Render(stage);
        return b;
    }
    static void Cover(){
        const int w=640,h=704;
        var image=PaintFrame(3*w,h,delegate(DrawingContext c) {
            for(int i=0;i<3;i++) {
                var art=themes[i];var panel=new Rect(0,0,w,h);
                c.PushTransform(new TranslateTransform(w*i,0));
                c.PushClip(new RectangleGeometry(panel));
                c.DrawRectangle(Paint.B(art.Dark),null,panel);
                Cinema.World(c,art,panel,2.15+i*.26,i==1?397:468,w/2,279,1,0,0,false);
                var v=Paint.Linear(Paint.A(art.Dark,0),Paint.A(art.Dark,.96));
                v.GradientStops.Add(new GradientStop(Paint.A(art.Dark,.37),.42));
                c.DrawRectangle(v,null,new Rect(0,461,w,243));
                Center(c,Type(art.Title,54,Brushes.White,true),w/2,572);
                var label=Type(names[i],25,Paint.B(art.Accent),false);
                Center(c,label,w/2,633);
                for(int a=-1;a<=1;a+=2){
                    double x=w/2+a*(label.Width/2+25);
                    c.DrawLine(Paint.P(art.Accent,1.4,.57),new Point(x,635),new Point(x+a*60,635));
                    Paint.Star(c,new Point(x,635),6,art.Accent,1,0);
                }
                c.Pop();c.Pop();
            }
            for(int k=1;k<=2;k++)c.DrawLine(Paint.P(Paint.Hex("bdefff"),2,.32),new Point(w*k,0),new Point(w*k,h));
        });
        var encoder=new JpegBitmapEncoder{QualityLevel=94};encoder.Frames.Add(BitmapFrame.Create(image));
        Directory.CreateDirectory("docs");
        using(var f=File.Create(Path.Combine("docs","preview.jpg")))encoder.Save(f);
        Console.WriteLine("docs/preview.jpg");
    }
    static RenderTargetBitmap Scene(Art art,double t) {
        return PaintFrame(W,H,delegate(DrawingContext c) {
            var area=new Rect(0,0,W,H);
            c.DrawRectangle(Paint.B(art.Dark),null,area);
            if(t<Cinema.Duration)Cinema.Intro(c,art,area,t,true);
            else Cinema.World(c,art,area,t,H*.76,W*.5,H*.495,1,0,0,false);
            double show=Paint.Ease((t-.93)/.48);
            if(show>0){
                c.PushOpacity(show);
                c.PushTransform(new TranslateTransform(58,H-132+(1-show)*14));
                Paint.Bloom(c,56,63,354,152,Paint.Hex("010823"),.69);
                c.DrawText(Type(art.Title,44,Brushes.White,true),new Point(0,0));
                c.DrawText(Type(names[(int)art.Host],20,Paint.B(art.Accent),false),new Point(2,65));
                c.Pop();c.Pop();
            }
            double fade=Paint.Ease((t-3.91)/.34);
            if(fade>0)c.DrawRectangle(Paint.Brush("050d20",fade),null,area);
        });
    }
    static void Movie(string ffmpeg){
        var settings=new ProcessStartInfo(ffmpeg,"-hide_banner -loglevel error -y -f rawvideo -pixel_format bgra -video_size "+
            W+"x"+H+" -framerate "+Fps+" -i pipe:0 -an -c:v libx264 -threads 4 -crf 16 -preset fast -pix_fmt yuv420p -movflags +faststart build/preview.mp4");
        settings.UseShellExecute=false;settings.CreateNoWindow=true;settings.RedirectStandardInput=true;
        Directory.CreateDirectory("build");
        using(var encoder=Process.Start(settings)){
            var bytes=new byte[W*H*4];
            using(var pipe=encoder.StandardInput.BaseStream){
                foreach(Art theme in themes){
                    Console.WriteLine(theme.Label);
                    for(int i=0;i<Length;i++){
                        var image=Scene(theme,(double)i/Fps);
                        image.CopyPixels(bytes,W*4,0);
                        pipe.Write(bytes,0,bytes.Length);
                    }
                }
            }
            encoder.WaitForExit();
            if(encoder.ExitCode!=0)throw new Exception("FFmpeg failed");
        }
        Console.WriteLine("build/preview.mp4");
    }
    [STAThread] static void Main(string[] args) {
        for(int i=0;i<3;i++)themes[i]=new Art((Host)i,"media");
        Cover();
        if(args.Length>0)Movie(args[0]);
    }
}
