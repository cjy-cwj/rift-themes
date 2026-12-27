using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
using System.Globalization;

namespace Rift {
    internal sealed class Art {
        public readonly Host Host;
        public readonly BitmapSource Landscape, Actor;
        public readonly string Label, Title, Subtitle;
        public readonly Color Accent, Glow, Dark;
        public readonly double Aspect;
        internal Art(Host host,string folder) {
            Host=host;
            int index=(int)host;
            Label=new [] {"Codex","DeepSeek Harness","Antigravity"}[index];
            Title=new [] {"霜隙","潮汐","星轨"}[index];
            Subtitle=new [] {"冰晶龙娘","深海大肥鱼","星航哈吉米"}[index];
            Landscape=Image(Path.Combine(folder,new []{"glacier.jpg","reef.jpg","orbit.jpg"}[index]));
            Actor=Image(Path.Combine(folder,new []{"frost.png","tide.png","nova.png"}[index]));
            Accent=Paint.Hex(new []{"8beaff","64ffeb","e3acff"}[index]);
            Glow=Paint.Hex(new []{"288ffe","00bad8","9a63ff"}[index]);
            Dark=Paint.Hex(new []{"081326","041b2b","140f28"}[index]);
            Aspect=(double)Actor.PixelWidth/Actor.PixelHeight;
        }
        internal static BitmapSource Image(string file) {
            BitmapImage b=new BitmapImage();
            using(FileStream f=File.OpenRead(file)) {
                b.BeginInit(); b.CacheOption=BitmapCacheOption.OnLoad;
                b.StreamSource=f; b.EndInit();
            }
            b.Freeze(); return b;
        }
    }

    internal static class Paint {
        public const double Tau=Math.PI*2;
        static Dictionary<uint, SolidColorBrush> colors=new Dictionary<uint,SolidColorBrush>();
        static Dictionary<string,Geometry> shapes=new Dictionary<string,Geometry>();
        public static double Sat(double a) { return Math.Min(1,Math.Max(0,a)); }
        public static double Ease(double a) {a=Sat(a);return a*a*(3-2*a);}
        public static double Out(double a) {a=1-Sat(a);return 1-a*a*a*a;}
        public static double F(double a) {return a-Math.Floor(a);}
        public static double R(int n) {
            unchecked {
                uint x=(uint)n*747796405u+2891336453u;
                uint word=((x>>((int)(x>>28)+4))^x)*277803737u;
                return ((word>>22)^word)/4294967296.0;
            }
        }
        public static Color Hex(string rgb) {
            int n=int.Parse(rgb,NumberStyles.HexNumber,CultureInfo.InvariantCulture);
            return Color.FromRgb((byte)(n>>16),(byte)(n>>8),(byte)n);
        }
        public static Color A(Color c,double a){c.A=(byte)(255*Sat(a)+.5);return c;}
        public static SolidColorBrush B(Color c,double a=1) {
            c=A(c,a);
            uint key=((uint)c.A<<24)|((uint)c.R<<16)|((uint)c.G<<8)|c.B;
            SolidColorBrush b;
            if(colors.TryGetValue(key,out b))return b;
            b=new SolidColorBrush(c);b.Freeze();
            if(colors.Count>=4096)colors.Clear();
            colors[key]=b;return b;
        }
        public static SolidColorBrush Brush(string s,double a=1){return B(Hex(s),a);}
        public static Pen P(Color c,double w,double a=1) {
            Pen p=new Pen(B(c,a),w);p.Freeze();return p;
        }
        public static Geometry Shape(string path) {
            Geometry g;
            if(!shapes.TryGetValue(path,out g)){
                g=Geometry.Parse(path);g.Freeze();shapes[path]=g;
            }
            return g;
        }
        public static LinearGradientBrush Linear(Color a,Color b,bool vertical=true) {
            var g=new LinearGradientBrush(a,b,new Point(0,0),vertical?new Point(0,1):new Point(1,0));
            return g;
        }
        public static void Bloom(DrawingContext d,double x,double y,double rx,double ry,Color c,double a) {
            if(rx<=.01||ry<=.01||a<=.003)return;
            RadialGradientBrush b=new RadialGradientBrush(A(c,a),A(c,0));
            b.GradientStops.Add(new GradientStop(A(c,a*.39),.4));
            d.DrawEllipse(b,null,new Point(x,y),rx,ry);
        }
        public static void Star(DrawingContext d,Point p,double r,Color c,double alpha,double rotation) {
            if(r<=.06||alpha<=.01)return;
            d.PushTransform(new TranslateTransform(p.X,p.Y));
            d.PushTransform(new RotateTransform(rotation));
            d.PushTransform(new ScaleTransform(r,r));
            d.DrawGeometry(B(c,alpha),null,Shape("M0,-1 Q.048,-.095 .82,0 Q.065,.092 0,1 Q-.05,.1 -.82,0 Q-.05,-.09 0,-1 Z"));
            d.Pop();d.Pop();d.Pop();
        }
        public static StreamGeometry Polygon(params Point[] points) {
            StreamGeometry g=new StreamGeometry();
            using(StreamGeometryContext ctx=g.Open()){
                ctx.BeginFigure(points[0],true,true);
                for(int i=1;i<points.Length;i++)ctx.LineTo(points[i],true,false);
            }
            g.Freeze();return g;
        }
        public static void Cover(DrawingContext d,BitmapSource image,Rect box,double zoom=1,double y=.48) {
            double scale=Math.Max(box.Width/image.PixelWidth,box.Height/image.PixelHeight)*zoom;
            double w=image.PixelWidth*scale,h=image.PixelHeight*scale;
            d.DrawImage(image,new Rect(box.X+(box.Width-w)/2,box.Y+(box.Height-h)*y,w,h));
        }
        // A triangular prism tumbling around two axes, sorted by signed face normal.
        public static void Shard(DrawingContext d,Point pos,double size,double angle,double spin,Art art,double alpha) {
            if(size<.22||alpha<.008)return;
            double len=size, half=size*(.21+.045*Math.Cos(spin*.7));
            double sx=Math.Sin(angle),cy=Math.Cos(angle);
            var top=new Point(pos.X+sx*len,pos.Y-cy*len);
            var bottom=new Point(pos.X-sx*len*.68,pos.Y+cy*len*.68);
            for(int k=0;k<3;k++) {
                double u=spin+k*Tau/3, v=u+Tau/3;
                double facing=Math.Cos(u+Math.PI/3);
                if(facing<-.001)continue;
                var p=new Point(pos.X+cy*half*Math.Sin(u)-sx*half*Math.Cos(u)*.36,pos.Y+sx*half*Math.Sin(u)+cy*half*Math.Cos(u)*.36);
                var q=new Point(pos.X+cy*half*Math.Sin(v)-sx*half*Math.Cos(v)*.36,pos.Y+sx*half*Math.Sin(v)+cy*half*Math.Cos(v)*.36);
                double glint=Math.Pow(Math.Max(0,Math.Cos(u+.33)),7);
                d.DrawGeometry(B(k==1?Colors.White:art.Accent,alpha*(.36+.40*facing+.22*glint)),null,Polygon(top,p,q));
                d.DrawGeometry(B(k==2?art.Glow:art.Accent,alpha*(.24+.25*facing)),null,Polygon(bottom,p,q));
                d.DrawLine(P(Colors.White,Math.Min(1.2,size*.12),alpha*(.36+.58*glint)),p,top);
            }
        }
        public static void Bubble(DrawingContext d,Point p,double r,Art art,double a) {
            if(a<.01)return;
            d.DrawEllipse(B(art.Glow,a*.12),P(art.Accent,Math.Max(.6,r*.082),.54*a),p,r,r);
            d.DrawEllipse(B(Colors.White,a*.93),null,new Point(p.X-r*.37,p.Y-r*.46),r*.23,r*.14);
            d.DrawEllipse(B(art.Accent,a*.47),null,new Point(p.X+r*.30,p.Y+r*.72),r*.20,r*.08);
        }
        public static void Dust(DrawingContext d,Art art,double w,double h,double t,int count,double opacity,double scale) {
            for(int i=1;i<=count;i++) {
                double depth=.28+.72*R(i+200), u=R(i+23), v=R(i+413),speed=(.53+depth*.8)*scale;
                double a=opacity*(.23+.7*depth)*(.74+.26*Math.Sin(i*11+t*1.68));
                if(art.Host==Host.Frost) {
                    double x=F(u+(t*speed*10+Math.Sin(i+t*.78)*14)/w)*w;
                    double y=F(v+t*speed*18/h)*h;
                    a*=Math.Min(1,Math.Min(y,h-y)/14);
                    if(i%13==0)Star(d,new Point(x,y),scale*(2+depth*4),Colors.White,a,t*32+i);
                    else {
                        if(i%5==0) Bloom(d,x,y,6*scale*depth,6*scale*depth,art.Accent,.32*a);
                        d.DrawEllipse(B(i%3==0?art.Accent:Colors.White,a),null,new Point(x,y),scale*(.52+1.12*depth),scale*(.52+1.12*depth));
                    }
                } else if(art.Host==Host.Tide) {
                    double y=F(v-t*speed*13/h)*h,x=u*w+Math.Sin(t*.67+v*18)*12*depth;
                    if(i%4==0) Bubble(d,new Point(x,y),scale*(2+depth*6),art,a);
                    else d.DrawEllipse(B(art.Accent,a*.75),null,new Point(x,y),scale*depth*1.6,scale*depth*1.6);
                } else {
                    double x=(u+.003*Math.Sin(t*.45+i))*w,y=F(v-t*.006*depth)*h;
                    double k=Math.Pow(.5+.5*Math.Cos(i*.2+t*(1+v)),4);
                    if(i%5==0) Star(d,new Point(x,y),(1+k*6)*scale,i%2==0?Colors.White:art.Accent,a,t*6);
                    else d.DrawEllipse(B(Colors.White,a*(.45+k*.55)),null,new Point(x,y),depth*1.28*scale,depth*1.28*scale);
                }
            }
        }
    }
}
