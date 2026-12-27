using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Rift {
    // The editor, tray, header and the offline renderer all use the same coordinates.
    internal sealed partial class WinterScene {
        internal static readonly Color Paper=Paint.Hex("F3FAFF"), Blue=Paint.Hex("2387f6"),
            Ice=Paint.Hex("75e5ff"),Edge=Paint.Hex("1774d8"),White=Colors.White;
        readonly string media;
        readonly Art dragon;
        BitmapSource snow,moon;
        internal WinterScene(Art art,string folder){dragon=art;media=folder;}
        internal BitmapSource Back(Scenery sky,Picture custom) {
            switch(sky){
                case Scenery.Snow:return snow??(snow=Art.Image(Path.Combine(media,"snowday.jpg")));
                case Scenery.Moon:return moon??(moon=Art.Image(Path.Combine(media,"moonrise.jpg")));
                case Scenery.Glacier:return dragon.Landscape;
                case Scenery.Custom:return custom==null?null:custom.Bitmap;
                default:return null;
            }
        }
        internal BitmapSource Front(HomeStyle s) {
            if(s.Hero==Figure.Dragon)return dragon.Actor;
            if(s.Hero==Figure.Custom&&s.Portrait!=null)return s.Portrait.Bitmap;
            return null;
        }
        internal Rect Placement(HomeStyle s,double w,double h,bool actor) {
            BitmapSource image=actor?Front(s):Back(s.Sky,s.Background);
            if(image==null)return Rect.Empty;
            double ratio=(double)image.PixelWidth/image.PixelHeight;
            if(actor){
                // Larger-than-life figures can be panned over the cropped portion.
                double fh=Math.Min(h*.895,w*(s.Hero==Figure.Dragon?.61:.86)/ratio)*s.Size;
                double fw=fh*ratio;
                return new Rect((w-fw)*s.X,(h-fh)*s.Y,fw,fh);
            }
            double bw=w,bh=h;
            if(s.Fit) {bw=Math.Min(w,h*ratio);bh=bw/ratio;}
            else {
                bw=Math.Max(w,h*ratio);bh=bw/ratio;
                // A wide strip should still show both banks and the waterline.
                // Keep the margins of panoramas at their natural proportions.
                if(s.Sky!=Scenery.Custom) {
                    bh=Math.Min(bh,h*1.13);
                    bw=Math.Min(bw,w*1.09);
                }
            }
            bw*=s.Zoom;bh*=s.Zoom;
            return new Rect((w-bw)*s.PanX,(h-bh)*s.PanY,bw,bh);
        }
        internal static void Nudge(HomeStyle style,Rect image,double w,double h,bool actor,double dx,double dy) {
            if(image.IsEmpty)return;
            if(Math.Abs(w-image.Width)>1){
                double delta=dx/(w-image.Width);
                if(actor)style.X=Paint.Sat(style.X+delta);else style.PanX=Paint.Sat(style.PanX+delta);
            }
            if(Math.Abs(h-image.Height)>1){
                double delta=dy/(h-image.Height);
                if(actor)style.Y=Paint.Sat(style.Y+delta);else style.PanY=Paint.Sat(style.PanY+delta);
            }
        }
        static Brush Feather(double span,bool vertical,double start,double end) {
            var b=new LinearGradientBrush();
            b.MappingMode=BrushMappingMode.Absolute;
            b.StartPoint=new Point(0,0);b.EndPoint=vertical?new Point(0,span):new Point(span,0);
            b.GradientStops.Add(new GradientStop(Colors.Transparent,0));
            b.GradientStops.Add(new GradientStop(Paint.A(White,.50),start*.45));
            b.GradientStops.Add(new GradientStop(White,start));
            b.GradientStops.Add(new GradientStop(White,1-end));
            b.GradientStops.Add(new GradientStop(Paint.A(White,.50),1-end*.48));
            b.GradientStops.Add(new GradientStop(Colors.Transparent,1));b.Freeze();
            return b;
        }
        static void Slice(DrawingContext d,BitmapSource b,Rect box,double u,double v,double start,double end){
            var brush=new ImageBrush(b){Viewbox=new Rect(u,0,v-u,1),ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,Stretch=Stretch.Fill};
            brush.Freeze();
            d.DrawRectangle(brush,null,new Rect(box.Left+start*box.Width,box.Top,(end-start)*box.Width+1.6,box.Height));
        }
        static void Panorama(DrawingContext d,BitmapSource b,Rect box,bool custom) {
            double scale=box.Width*b.PixelHeight/(box.Height*b.PixelWidth);
            if(custom||scale<=1.10){d.DrawImage(b,box);return;}
            // Expand the empty central sky, never the moon, branch, or the palace.
            double margin=.315/scale;
            Slice(d,b,box,0,.315,0,margin);
            Slice(d,b,box,.315,.685,margin,1-margin);
            Slice(d,b,box,.685,1,1-margin,1);
        }
        void Horizon(DrawingContext d,HomeStyle s,double w,double h,double t,double px,double py,double power) {
            BitmapSource sky=s.Sky==Scenery.Custom?s.Background.At(t):Back(s.Sky,s.Background);
            bool day=s.Sky==Scenery.Snow||s.Sky==Scenery.Clear;
            if(sky!=null&&s.Opacity>0) {
                Rect placement=Placement(s,w,h,false);
                d.PushOpacity(s.Opacity);
                d.PushOpacityMask(Feather(w,false,day?.072:.11,day?.066:.11));
                d.PushOpacityMask(Feather(h,true,day?.155:.20,day?.22:.30));
                Panorama(d,sky,placement,s.Sky==Scenery.Custom);
                d.Pop();d.Pop();d.Pop();
            }
            if(s.On(Fx.Aurora)&&power>.001) {
                d.PushOpacityMask(Feather(h,true,.23,.27));
                Curtain(d,w,h,t,px,py,power,day);
                d.Pop();
            }
        }
        internal void Draw(DrawingContext d,HomeStyle s,Rect box,double time,double motion,double lookX,double lookY,bool pinned=false) {
            double w=box.Width,h=box.Height;
            if(w<1||h<1)return;
            double live=motion>0&&s.Speed>0?1:0;
            double t=live*s.Speed*time;
            double px=s.On(Fx.Follow)?live*lookX:0,py=s.On(Fx.Follow)?live*lookY:0;
            double power=Math.Min(1.38,s.Strength);
            d.PushTransform(new TranslateTransform(box.Left,box.Top));
            d.PushClip(new RectangleGeometry(new Rect(0,0,w,h)));
            Rect figure=Placement(s,w,h,true);
            if(pinned&&!figure.IsEmpty){
                double k=Math.Min(.87*h/figure.Height,.94*w/figure.Width);
                figure=new Rect((w-figure.Width*k)/2,(h-figure.Height*k)/2,figure.Width*k,figure.Height*k);
            }
            double x=figure.IsEmpty?w*.5:figure.Left+figure.Width*.5,
                y=figure.IsEmpty?h*.50:figure.Top+figure.Height*.50;
            double size=figure.IsEmpty?Math.Min(h*.87,w*.55):Math.Min(figure.Height,figure.Width*1.4);
            double kSize=Math.Max(.55,Math.Min(1.55,h/256));
            if(!pinned) {
                Horizon(d,s,w,h,t,px,py,power);
                if(s.On(Fx.Comets)&&power>0)Comets(d,w,h,t,kSize,power);
                if(s.On(Fx.Snow)&&power>0)Snowflakes(d,w,h,t,px,py,s.Strength,kSize,false);
                if(s.On(Fx.Crystals)&&power>0)Prisms(d,w,h,t,x,y,size,px,py,power);
                if(s.On(Fx.Ripples)&&power>0)Pool(d,x,Math.Min(y+size*.431,h*.91),size,t,power);
            }
            if(s.On(Fx.Halo)&&power>0)Ring(d,x,y,size*.471,t,power);
            if(!figure.IsEmpty) {
                double floating=s.On(Fx.Float)?live:0;
                if(s.Hero==Figure.Dragon) {
                    Actor.Draw(d,dragon,x,y,figure.Height,t*floating,
                        floating>0||s.On(Fx.Follow)?live:0,px,py,
                        s.On(Fx.Crystals)&&power>0,s.On(Fx.Halo)&&power>0);
                } else {
                    d.PushTransform(new TranslateTransform(px*size*.032,
                        size*(py*.021+floating*.021*Math.Sin(t*1.37))));
                    if(s.On(Fx.Halo)&&power>0)Paint.Bloom(d,x,y,figure.Width*.7,figure.Height*.74,Blue,.32*power);
                    d.DrawImage(s.Portrait.At(t),figure);
                    d.Pop();
                }
            }
            if(!pinned&&s.On(Fx.Snow)&&power>0)Snowflakes(d,w,h,t,px,py,s.Strength,kSize,true);
            d.Pop();d.Pop();
        }
    }
}
