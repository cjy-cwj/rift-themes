using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Rift;

internal static class StudioTests {
    const int W=830,H=218;
    static byte[] Frame(WinterScene sky,HomeStyle style,double t,double x=0,double y=0,double motion=1){
        var visual=new DrawingVisual();
        using(var d=visual.RenderOpen())sky.Draw(d,style,new Rect(0,0,W,H),t,motion,x,y);
        var b=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);b.Render(visual);
        byte[] pixels=new byte[W*H*4];b.CopyPixels(pixels,W*4,0);
        return pixels;
    }
    static int Changes(byte[] a,byte[] b) {
        int n=0;
        for(int i=0;i<a.Length;i+=4)
            if(Math.Abs(a[i]-b[i])+Math.Abs(a[i+1]-b[i+1])+Math.Abs(a[i+2]-b[i+2])+Math.Abs(a[i+3]-b[i+3])>24)n++;
        return n;
    }
    static void Press(HomeEditor e,string name) {
        var b=e.Part<ButtonBase>(name);b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent,b));
    }
    static void Layout(HomeEditor editor,int w,int h) {
        editor.View.Measure(new Size(w,h));editor.View.Arrange(new Rect(0,0,w,h));editor.View.UpdateLayout();
    }
    static void AnimatedGif(WinterScene scene,string scratch,Action<bool,string> check){
        string file=Path.Combine(scratch,"雪.gif"),preset=Path.Combine(scratch,"snow.rift");
        var enc=new GifBitmapEncoder();
        for(int i=0;i<3;i++){
            byte[] pattern=new byte[128*72*4];
            for(int j=0;j<pattern.Length;j+=4){
                pattern[j+i]=225;
                pattern[j+3]=255;
            }
            var b=BitmapSource.Create(128,72,96,96,PixelFormats.Bgra32,null,pattern,128*4);
            var md=new BitmapMetadata("gif");
            md.SetQuery("/grctlext/Delay",(ushort)(i==1?20:10));
            enc.Frames.Add(BitmapFrame.Create(b,null,md,null));
        }
        using(var stream=File.Create(file))enc.Save(stream);
        // Some WIC encoders drop a caller-supplied delay. Set the three graphic
        // control extension fields explicitly in this synthetic test fixture.
        byte[] gif=File.ReadAllBytes(file);
        int fields=0;
        for(int i=0;i<gif.Length-8;i++){
            if(gif[i]==0x21&&gif[i+1]==0xF9&&gif[i+2]==4&&gif[i+7]==0){
                gif[i+4]=(byte)(fields==1?20:10);gif[i+5]=0;fields++;
            }
        }
        check(fields==3,"three time markers in test file");File.WriteAllBytes(file,gif);
        Picture pic=Picture.Open(file,true);File.Delete(file);
        check(pic.Animated&&pic.Bitmap.IsFrozen&&pic.At(.095)==pic.Bitmap,"gif opens on first frame");
        check(pic.At(.11)!=pic.Bitmap&&pic.At(.11)==pic.At(.28)&&pic.At(.33)!=pic.At(.28)&&pic.At(.41)==pic.Bitmap,"GIF variable duration and loop");
        var style=new HomeStyle{Effects=Fx.None,Sky=Scenery.Clear};style.Use(pic,true);
        check(!style.Still&&Changes(Frame(scene,style,0),Frame(scene,style,.31))>5000,"animated imported actor with effects disabled");
        style.Sky=Scenery.Custom;style.Hero=Figure.None;style.Background=pic;style.Save(preset,true);
        var loaded=HomeStyle.Load(preset);
        check(loaded.Background.Animated&&loaded.Portrait==null&&Changes(Frame(scene,loaded,.15),Frame(scene,style,.15))==0,"animated background persists");
        check(Changes(Frame(scene,loaded,.15),Frame(scene,loaded,.33))>15000,"GIF background plays");
        loaded.Speed=0;
        check(loaded.Still&&Changes(Frame(scene,loaded,.15),Frame(scene,loaded,.33))==0,"freeze animation");
        // Four single-pixel updates on a transparent 4x1 canvas. The second
        // patch restores the previous canvas, the third clears its rectangle.
        using(var stream=File.Create(file)){
            byte[] first={71,73,70,56,57,97,4,0,1,0,128,0,0,0,0,0,70,192,255};
            stream.Write(first,0,first.Length);
            byte left=0;
            foreach(byte disposal in new byte[]{1,3,2,1}){
                byte[] update={33,249,4,(byte)(disposal*4+1),10,0,0,0,44,left++,0,0,0,1,0,1,0,0,2,2,76,1,0};
                stream.Write(update,0,update.Length);
            }
            stream.WriteByte(59);
        }
        var offset=Picture.Open(file,false);File.Delete(file);
        int frameIndex=0;
        foreach(int mask in new[]{1,3,5,9}){
            var pixels=new byte[16];offset.At(frameIndex*.10+.02).CopyPixels(pixels,16,0);
            int bits=0;
            for(int i=0;i<4;i++)if(pixels[i*4+3]>200)bits|=1<<i;
            check(bits==mask,"GIF offset, disposal and transparency "+frameIndex);frameIndex++;
        }
    }
    internal static void Run(string root,string scratch,Action<bool,string> check){
        string folder=Path.Combine(root,"media"),local=Path.Combine(scratch,"private.rift"),shared=Path.Combine(scratch,"export.rift");
        var art=new Art(Host.Frost,folder);var winter=new WinterScene(art,folder);
        AnimatedGif(winter,scratch,check);
        var options=new HomeStyle();
        var original=Frame(winter,options,.28);
        check(Changes(original,Frame(winter,options,1.6))>3800,"day scene animates");
        check(original[3]<16&&original[(W/2+W*(H/2))*4+3]>240,"edges and body opacity");
        check(Changes(original,Frame(winter,options,.28,.86,.7))>2300,"pointer parallax");
        check(Changes(Frame(winter,options,0,0,0,0),Frame(winter,options,2,.67,.45,0))==0,"reduced motion is stationary");
        var zero=options.Copy();zero.Speed=0;
        check(Changes(Frame(winter,zero,0),Frame(winter,zero,16.1,1,-1))==0,"zero speed freezes pointer");
        foreach(Fx fx in new[]{Fx.Snow,Fx.Crystals,Fx.Halo,Fx.Comets,Fx.Aurora,Fx.Ripples,Fx.Float,Fx.Follow}) {
            var alone=options.Copy();alone.Effects=fx;
            var none=options.Copy();none.Effects=Fx.None;
            check(Changes(Frame(winter,none,.41,.95,.57),Frame(winter,alone,.41,.95,.57))>40,"independent layer "+fx);
        }
        foreach(Scenery scene in new[]{Scenery.Moon,Scenery.Glacier,Scenery.Clear}){
            var sample=options.Copy();sample.Sky=scene;
            check(Changes(original,Frame(winter,sample,.28))>W*H*.43,"different scenery "+scene);
        }
        var empty=options.Copy();empty.Sky=Scenery.Clear;empty.Hero=Figure.None;empty.Effects=Fx.None;
        check(Frame(winter,empty,.5).All(n=>n==0),"empty scene fully transparent");
        var image=Path.Combine(scratch,"temporary-photo.jpg");File.Copy(Path.Combine(folder,"reef.jpg"),image);
        var portrait=Path.Combine(scratch,"透明角色.png");File.Copy(Path.Combine(folder,"nova.png"),portrait);
        var custom=new HomeStyle();custom.Use(Picture.Open(image,false),false);custom.Use(Picture.Open(portrait,true),true);
        File.Delete(image);File.Delete(portrait);
        check(custom.Background.Bitmap.IsFrozen&&custom.Portrait.Bitmap.IsFrozen,"both imported images survive original removal");
        custom.Speed=.8;custom.Strength=.35;custom.Size=.75;custom.X=.73;custom.Y=.14;custom.Opacity=.77;
        custom.Zoom=1.22;custom.PanX=.6;custom.PanY=.9;custom.Fit=true;
        custom.Save(local,false);
        var restored=HomeStyle.Load(local);
        check(restored.Size==.75&&restored.X==.73&&restored.Speed==.8&&restored.Fit&&restored.PanY==.9,"settings round trip");
        check(Changes(Frame(winter,restored,.5),Frame(winter,custom,.5))==0,"restored scene is pixel identical");
        var owner=custom.Copy();owner.Hero=Figure.Dragon;owner.Sky=Scenery.Snow;
        owner.Save(shared,true);
        check(new FileInfo(shared).Length<128&&HomeStyle.Load(shared).Portrait==null&&HomeStyle.Load(shared).Background==null,"export excludes both unused pictures");
        owner.Sky=Scenery.Custom;owner.Save(shared,true);
        check(HomeStyle.Load(shared).Background!=null&&HomeStyle.Load(shared).Portrait==null,"export only active pictures");
        var portable=File.ReadAllBytes(shared);
        foreach(int invalid in new[]{0,8,12,16,21,93}) {
            var fixture=(byte[])portable.Clone();
            for(int j=0;j<(invalid==21?8:4);j++)fixture[invalid+j]=255;
            File.WriteAllBytes(shared,fixture);
            bool fails=false;
            try{HomeStyle.Load(shared);}catch(InvalidDataException){fails=true;}
            check(fails,"reject malformed preset at "+invalid);
        }
        var broken=custom.Copy();broken.Zoom=double.NaN;
        bool denied=false;
        try{broken.Save(local,false);}catch(InvalidDataException){denied=true;}
        check(denied&&HomeStyle.Load(local).Zoom==1.22,"reject invalid draft without replacing saved preferences");
        var wide=custom.Copy();wide.Fit=false;wide.Zoom=2;
        Rect crop=winter.Placement(wide,W,H,false);
        WinterScene.Nudge(wide,crop,W,H,false,99,0);
        Rect shifted=winter.Placement(wide,W,H,false);
        check(Math.Abs(shifted.Left-crop.Left-99)<.01,"background drag follows hand");
        check(Math.Abs(crop.Width/crop.Height-wide.Background.Bitmap.PixelWidth/(double)wide.Background.Bitmap.PixelHeight)<.0001,"never distort uploaded pictures");
        var split=new HomeLayout(IntPtr.Zero,new Rect(0,0,2560,1528),1.5);
        split.Consider(new Rect(433,690,697,60));split.Place();
        check(split.Home&&split.Band.Left>=413&&split.Band.Right<=1150,"split view keeps both sidebars clear");
        var modal=new HomeLayout(IntPtr.Zero,new Rect(0,0,1320,820),1);
        modal.Consider(new Rect(420,388,700,42));modal.Modal=true;modal.Place();
        check(!modal.Home,"modal hides scene");
        var editor=new HomeEditor(winter,options);
        HomeStyle committed=null;editor.Commit=delegate(HomeStyle s){committed=s;};
        editor.Switch(art);Layout(editor,1144,788);
        check(editor.Scene.ActualWidth>1000&&editor.Scene.ActualHeight>276&&!editor.Dirty,"editor layout");
        Press(editor,"Moon");Press(editor,"Soft");editor.Part<Slider>("Speed").Value=70;
        check(editor.Dirty&&editor.Draft.Sky==Scenery.Moon&&editor.Draft.Speed==.7&&!editor.Draft.On(Fx.Comets)&&options.Speed==1,"tile and effects controls change draft only");
        Press(editor,"MovePerson");editor.Drag(-86,8);
        check(editor.Draft.X<.47&&editor.Draft.Y>.52,"drag control");
        Press(editor,"Apply");
        check(committed!=null&&committed.X==editor.Draft.X&&!editor.Dirty,"apply from editor");
        Press(editor,"Off");Press(editor,"Clear");Press(editor,"HideHero");
        check(editor.Draft.Sky==Scenery.Clear&&editor.Draft.Hero==Figure.None&&editor.Draft.Effects==Fx.None,"all layers off");
        Press(editor,"Undo");check(editor.Draft.Same(committed),"undo returns to applied settings");
        editor.Replace(restored);Press(editor,"Reset");check(editor.Draft.Same(options),"restore defaults clears cached local artwork");
        Layout(editor,981,654);
        check(editor.Scene.ActualHeight>152&&editor.Part<Button>("PickSky").ActualWidth>61&&editor.Part<Button>("Apply").ActualWidth>112,"compact editor");
        editor.Switch(new Art(Host.Tide,folder));Layout(editor,981,654);
        check(!editor.Editing&&editor.Part<Grid>("Editing").Visibility==Visibility.Collapsed&&editor.Scene.ActualHeight>420,"DSH keeps dedicated preview");
        editor.Switch(new Art(Host.Orbit,folder));editor.Switch(art);
        check(editor.Editing&&editor.Draft.Same(options),"switching tabs preserves edits");
        var testKit=new Package(root,Path.Combine(scratch,"studio-app"),"","","");
        testKit.ProgramFiles(System.Reflection.Assembly.GetExecutingAssembly().Location);
        options.Save(Path.Combine(testKit.Data,HomeStyle.LocalFile),false);
        testKit.ProgramFiles(System.Reflection.Assembly.GetExecutingAssembly().Location);
        check(Package.Clean(testKit.App)&&File.Exists(Path.Combine(testKit.App,"media","snowday.jpg")),"install all scenery");
        check(testKit.RemoveProgram()&&File.Exists(Path.Combine(testKit.Data,HomeStyle.LocalFile)),"uninstall preserves private preset");
    }
}
