using System;
using System.Windows;
using System.Windows.Media;

namespace Rift {
    internal sealed partial class WinterScene {
        static void Curtain(DrawingContext d,double w,double h,double t,double px,double py,double strength,bool day) {
            // Four translucent curtains travel at different phases. A moving crest
            // glows along the lower hem, with a soft gradient toward the sky.
            Paint.Bloom(d,w*(.32+.028*Math.Sin(t*.31)),h*.47,w*.30,h*.78,Ice,.28*strength);
            Paint.Bloom(d,w*(.65+.038*Math.Cos(t*.24)),h*.32,w*.28,h*.60,Blue,.29*strength);
            for(int j=0;j<4;j++) {
                double phase=t*(.24+.028*j)+j*.49+px*.17;
                var color=j%2==0?(day?Ice:Paint.Hex("4affeb")):(day?White:Paint.Hex("acacff"));
                var path=new StreamGeometry();
                using(var c=path.Open()){
                    for(int n=0;n<=42;n++) {
                        double u=n/42.0;
                        double v=.28+j*.034+.125*Math.Sin(u*7.4+phase)+.038*Math.Sin(u*13.3-.68*phase)+py*.019;
                        Point q=new Point(w*u,h*v);
                        if(n==0)c.BeginFigure(q,true,true);else c.LineTo(q,true,false);
                    }
                    c.LineTo(new Point(w,-.42*h),false,false);
                    c.LineTo(new Point(0,-.42*h),false,false);
                }
                path.Freeze();
                var g=Paint.Linear(Paint.A(color,0),Paint.A(color,(day?.18:.29)*strength));
                g.GradientStops.Add(new GradientStop(Paint.A(color,.018*strength),.52));g.Freeze();
                d.DrawGeometry(g,Paint.P(color,.92,(day?.28:.44)*strength),path);
            }
        }
        static void Ring(DrawingContext d,double x,double y,double r,double t,double power) {
            d.PushTransform(new TranslateTransform(x,y));
            Point o=new Point();
            Paint.Bloom(d,0,0,r*1.38,r*1.38,Blue,.43*power);
            d.DrawEllipse(null,Paint.P(Ice,Math.Max(.85,r*.033),.31*power),o,r,r);
            d.DrawEllipse(null,Paint.P(White,1.22,.86*power),o,r,r);
            d.DrawEllipse(null,Paint.P(White,.8,.55*power),o,r*1.078,r*1.078);
            d.DrawEllipse(null,Paint.P(Blue,.7,.39*power),o,r*1.097,r*1.097);
            var dash=Paint.P(White,.83,.74*power);
            var hour=Paint.P(White,1.26,.95*power);
            for(int i=0;i<72;i++){
                double a=t*.098+i*Paint.Tau/72;
                double cx=Math.Cos(a),sy=Math.Sin(a);
                double b=i%6==0?1.069:i%3==0?1.046:1.029;
                d.DrawLine(i%6==0?hour:dash,new Point(cx*r*1.009,sy*r*1.009),new Point(cx*r*b,sy*r*b));
            }
            for(int i=0;i<8;i++){
                double a=i*Paint.Tau/8-t*.123;
                Point p=new Point(r*1.078*Math.Cos(a),r*1.078*Math.Sin(a));
                double shine=.6+.4*Math.Cos(i+1.79*t);
                Paint.Bloom(d,p.X,p.Y,r*.155,r*.155,Ice,.78*power*shine);
                Paint.Star(d,p,r*(.044+.050*shine),White,.95*power,a*180/Math.PI);
            }
            d.Pop();
        }
        static void Pool(DrawingContext d,double x,double y,double scale,double t,double power) {
            Paint.Bloom(d,x,y,scale*.87,scale*.088,Blue,.37*power);
            Paint.Bloom(d,x,y,scale*.6,scale*.047,White,.88*power);
            var center=new Point(x,y);
            for(int i=0;i<3;i++){
                double life=Paint.F(t*.34+i/3.0);
                double rx=scale*(.27+.60*life),ry=rx*.095;
                double a=Math.Sin(life*Math.PI)*.9*power;
                d.DrawEllipse(null,Paint.P(Blue,1.7,.42*a),center,rx,ry);
                d.DrawEllipse(null,Paint.P(White,1.05,a),center,rx,ry);
                double theta=i*2+t*(i%2==0?.61:-.41);
                Paint.Star(d,new Point(x+rx*Math.Cos(theta),y+ry*Math.Sin(theta)),scale*.035,White,a,0);
            }
        }
        static void Comets(DrawingContext d,double w,double h,double t,double scale,double strength) {
            for(int i=0;i<5;i++){
                double v=Paint.F(t/(5.1+Paint.R(i)*2.1)+i*.348+.112);
                if(v>.32)continue;
                double u=v/.32,dir=i%3==1?1:-1;
                double x=w*((dir>0?.16:.84)+dir*(u*.28-.052)+.145*(Paint.R(i*13)-.5));
                double y=h*(.08+.44*u+.13*Paint.R(i+55));
                double a=Math.Sin(Math.PI*u)*strength;
                double tail=Math.Min(w*.18,scale*208)*Math.Sin(Math.PI*u);
                Vector ray=new Vector(-dir*tail,-tail*.245);
                var tip=new Point(x,y);var end=tip+ray;
                var line=new LinearGradientBrush(Paint.A(White,a),Paint.A(Ice,0),tip,end);
                line.MappingMode=BrushMappingMode.Absolute;
                d.DrawLine(new Pen(line,scale*1.21),tip,end);
                Vector wing=new Vector(-.24*dir*scale,1.84*scale);
                d.DrawGeometry(line,null,Paint.Polygon(tip+wing,tip-wing,end));
                Paint.Bloom(d,x,y,scale*20,scale*12,Ice,.82*a);
                Paint.Star(d,tip,scale*6.4,White,a,22);
            }
        }
        static void Prisms(DrawingContext d,double w,double h,double t,double x,double y,double sz,double px,double py,double power) {
            for(int i=0;i<12;i++){
                double side=i%2==0?-1:1;
                double depth=Paint.R(i*33+1);
                double a=i*1.73+.31*t;
                double dx=side*((.56+.085*Math.Sin(a))*sz+Paint.R(87+i)*w*.27);
                double qx=x+dx+px*h*.044*depth,qy=y+(Paint.R(212+i)*.62-.31+.047*Math.Cos(a*1.6))*h+py*h*.034;
                double radius=h*(.024+depth*.064);
                if(qx<radius||qx>w-radius)continue;
                double opacity=power*(.4+.4*depth)*Paint.Sat((h*.47-Math.Abs(qy-h*.5))/radius);
                if(opacity<=0)continue;
                d.PushTransform(new TranslateTransform(qx,qy));
                d.PushTransform(new RotateTransform(side*18+Math.Sin(t*.49+i)*18));
                double thick=radius*(.26+.15*Math.Cos(a));
                Point north=new Point(0,-radius),south=new Point(0,radius*.78);
                Point west=new Point(-thick,-radius*.03),east=new Point(thick,radius*.092);
                Point inner=new Point(thick*.58*Math.Cos(a*1.6),radius*.12*Math.Sin(a));
                d.DrawGeometry(Paint.B(White,.92*opacity),null,Paint.Polygon(north,west,inner));
                d.DrawGeometry(Paint.B(Ice,.94*opacity),null,Paint.Polygon(north,inner,east));
                d.DrawGeometry(Paint.B(Edge,.84*opacity),null,Paint.Polygon(south,west,inner));
                d.DrawGeometry(Paint.B(Blue,.51*opacity),null,Paint.Polygon(south,east,inner));
                d.DrawGeometry(null,Paint.P(White,.94,.85*opacity),Paint.Polygon(north,east,south,west));
                Paint.Star(d,north,radius*.40,White,opacity*Math.Pow(.5+.5*Math.Sin(t*1.58+i),4),0);
                d.Pop();d.Pop();
            }
        }
        static void Flake(DrawingContext d,Point p,double r,double angle,double a){
            var stroke=Paint.P(White,Math.Max(.60,r*.14),a);
            d.PushTransform(new TranslateTransform(p.X,p.Y));
            for(int i=0;i<6;i++){
                double u=angle+i*Math.PI/3;
                Vector v=new Vector(Math.Cos(u)*r,Math.Sin(u)*r),n=new Vector(-v.Y,v.X);
                d.DrawLine(stroke,new Point(),(Point)v);
                Point b=(Point)(v*.50);
                d.DrawLine(stroke,b,(Point)(v*.71+n*.22));
                d.DrawLine(stroke,b,(Point)(v*.71-n*.22));
            }
            d.Pop();
        }
        static void Snowflakes(DrawingContext d,double w,double h,double t,double px,double py,double strength,double scale,bool front) {
            int count=(int)Math.Round(Math.Min(128,Math.Max(30,w*h/3050))*(front?.28:.95)*strength);
            for(int j=1;j<=count;j++) {
                int i=j+(front?700:0);
                double depth=Paint.R(i+85);
                double u=Paint.R(10*i+38),v=Paint.R(i+39),wind=t*(8+depth*8);
                double x=Paint.F(u+(wind+Math.Sin(.73*t+i*9)*16+px*8*depth)/w)*w;
                double y=Paint.F(v+(t*(front?29:13)*(depth+.55)+py*8*depth)/h)*h;
                double a=Paint.Sat(Math.Min(Math.Min(y,h-y),Math.Min(x,w-x))/21)*(.48+depth*.48);
                if(a<.01)continue;
                Point p=new Point(x,y);
                double b=scale*(.39+.8*depth)*(front?1.74:1);
                if(front&&i%5==0)Flake(d,p,4.12*b,.48*t+i,a*.91);
                else if(i%8==0)Paint.Star(d,p,4*b,White,a*(.72+.28*Math.Sin(t*2+i)),t*16+i);
                else {
                    if(front) Paint.Bloom(d,x,y,5*b,5*b,Ice,.37*a);
                    d.DrawEllipse(Paint.B(i%4==0?Ice:White,a),null,p,b,b);
                }
            }
        }
    }
}
