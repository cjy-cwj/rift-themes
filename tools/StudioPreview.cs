// The panel and the foreground layers are rendered in memory with the production
// controls. This exporter never opens or captures another window or a local preset.
using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Rift;

internal static class StudioPreview {
    const int W=1152,H=792,Rate=30;
    static HomeEditor editor;
    static WinterScene renderer;
    static Art art;
    static void Panel(double t,double x,double y) {
        editor.Scene.Elapsed=t;
        editor.Scene.LookX=x;editor.Scene.LookY=y;
        editor.Scene.InvalidateVisual();
        editor.View.Measure(new Size(W,H));
        editor.View.Arrange(new Rect(0,0,W,H));
        editor.View.UpdateLayout();
    }
    static void Press(string name){
        var button=editor.Part<ButtonBase>(name);
        button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,button));
    }
    static void Picture(BitmapSource image,string path){
        var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
        using(var f=File.Create(path))png.Save(f);
        Console.WriteLine(path);
    }
    static void Stills(){
        Panel(.295,0,0);
        var shot=new RenderTargetBitmap(W*3/2,H*3/2,144,144,PixelFormats.Pbgra32);
        shot.Render(editor.View);
        Picture(shot,"docs/studio.png");
        var scene=new DrawingVisual();
        RenderOptions.SetBitmapScalingMode(scene,BitmapScalingMode.HighQuality);
        using(var d=scene.RenderOpen()){
            var box=new Rect(0,0,1176,332);
            d.DrawRectangle(Paint.B(WinterScene.Paper),null,box);
            renderer.Draw(d,editor.Draft,box,.29,1,0,0);
        }
        var b=new RenderTargetBitmap(1764,498,144,144,PixelFormats.Pbgra32);
        b.Render(scene);Picture(b,"build/snowday.png");
    }
    static void Animate(string path){
        const int width=W*5/4,height=H*5/4;
        var spec=new ProcessStartInfo(path,"-hide_banner -loglevel error -y -f rawvideo -pixel_format bgra -video_size "+
            width+"x"+height+" -framerate "+Rate+" -i pipe:0 -an -c:v libx264 -threads 4 -crf 16 -preset fast -pix_fmt yuv420p -movflags +faststart build/studio.mp4");
        spec.UseShellExecute=false;spec.CreateNoWindow=true;spec.RedirectStandardInput=true;
        using(var encoder=Process.Start(spec)){
            var bytes=new byte[width*height*4];
            using(var pipe=encoder.StandardInput.BaseStream){
                for(int i=0;i<Rate*13;i++){
                    double t=(double)i/Rate;
                    if(i==Rate*3)Press("Moon");
                    if(i==Rate*4)Press("Soft");
                    if(i==Rate*5)Press("MovePerson");
                    if(i>=Rate*5&&i<Rate*6) {
                        double distance=Paint.Ease(t+1.0/Rate-5)-Paint.Ease(t-5);
                        editor.Drag(215*distance,0);
                    }
                    if(i==Rate*7){Press("Glacier");Press("On");}
                    if(i==Rate*8)editor.Part<Slider>("Strength").Value=160;
                    if(i==Rate*9)Press("Clear");
                    if(i==Rate*10)Press("Undo");
                    double px=.57*Math.Sin(t*1.3),py=.28*Math.Sin(t*1.77);
                    Panel(t,px,py);
                    var frame=new RenderTargetBitmap(width,height,120,120,PixelFormats.Pbgra32);
                    frame.Render(editor.View);
                    frame.CopyPixels(bytes,width*4,0);pipe.Write(bytes,0,bytes.Length);
                }
            }
            encoder.WaitForExit();if(encoder.ExitCode!=0)throw new IOException("Video export failed");
        }
        Console.WriteLine("build/studio.mp4");
    }
    [STAThread] static int Main(string[] args){
        try{
            Directory.CreateDirectory("docs");Directory.CreateDirectory("build");
            art=new Art(Host.Frost,"media");renderer=new WinterScene(art,"media");
            editor=new HomeEditor(renderer,new HomeStyle());
            editor.GetStatus=delegate{return "已应用到 Codex 新对话页  ·  仅保存在本机";};
            editor.Switch(art);
            Stills();
            if(args.Length>0)Animate(args[0]);
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
    }
}
