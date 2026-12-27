using System;
using System.Windows;
using System.Windows.Media;

namespace Rift {
    internal static class Cinema {
        public const double Duration=1.88;
        static void Sigil(DrawingContext d,Art art,double x,double y,double radius,double t,double power) {
            d.PushTransform(new TranslateTransform(x,y));
            for(int band=0;band<2;band++){
                double r=radius*(band==0?1:1.09);
                d.PushTransform(new RotateTransform((band==0?1:-1)*t*(band==0?7:4)));
                d.DrawEllipse(null,Paint.P(art.Accent,.85,power*(band==0?.42:.18)),new Point(0,0),r,r);
                for(int k=0;k<60;k++){
                    double a=k*Math.PI/30;
                    double outer=r+(k%5==0?radius*.052:radius*.016);
                    double cx=Math.Cos(a),sy=Math.Sin(a);
                    if(band==0){
                        d.DrawLine(Paint.P(art.Accent,k%5==0?1:.55,power*(k%5==0?.8:.38)),new Point(cx*r,sy*r),new Point(cx*outer,sy*outer));
                    }else if(k%10==0) {
                        Paint.Star(d,new Point(r*cx,r*sy),Math.Max(2,r*.044),Colors.White,power*.91,k*6);
                    }
                }
                d.Pop();
            }
            d.Pop();
        }

        public static void World(DrawingContext d,Art art,Rect box,double t,double actorHeight,
            double centerX,double centerY,double motion,double focusX,double focusY,bool header,double zoom=1) {
            double w=box.Width,h=box.Height;
            if(w<=0||h<=0)return;
            d.PushTransform(new TranslateTransform(box.Left,box.Top));
            d.PushClip(new RectangleGeometry(new Rect(0,0,w,h)));
            if(header) {
                var mask=Paint.Linear(Colors.Transparent,Colors.Transparent);
                mask.MappingMode=BrushMappingMode.Absolute;
                mask.EndPoint=new Point(0,h);
                mask.GradientStops.Add(new GradientStop(Colors.White,.22));
                mask.GradientStops.Add(new GradientStop(Colors.White,.64));
                mask.GradientStops.Add(new GradientStop(Paint.A(Colors.White,.48),.85));
                d.PushOpacityMask(mask);
                var edge=Paint.Linear(Colors.Transparent,Colors.Transparent,false);
                edge.MappingMode=BrushMappingMode.Absolute;
                edge.EndPoint=new Point(w,0);
                edge.GradientStops.Add(new GradientStop(Colors.White,.095));
                edge.GradientStops.Add(new GradientStop(Colors.White,.905));
                d.PushOpacityMask(edge);
            }
            Rect area=new Rect(0,0,w,h);
            if(w/h>2.9) {
                // Narrow stage: preserve the entire ridge, adding sky through the gradient.
                d.DrawImage(art.Landscape,new Rect(-w*.015,-h*.20,w*1.03,h*1.4));
            } else Paint.Cover(d,art.Landscape,area,zoom);
            var shade=Paint.Linear(Paint.A(art.Dark,header?.13:.23),Paint.A(art.Dark,header?.16:.7));
            shade.GradientStops.Add(new GradientStop(Paint.A(art.Dark,.02),.48));
            d.DrawRectangle(shade,null,area);
            if(header) { d.Pop();d.Pop(); }
            if(art.Host==Host.Frost) {
                double pos=.26+.055*Math.Sin(t*.35);
                Paint.Bloom(d,w*pos,h*.32,w*.31,h*.40,Paint.Hex("3adfdc"),.16);
                Paint.Bloom(d,w*(1-pos),h*.42,w*.22,h*.7,art.Glow,.22);
            }
            if(art.Host==Host.Tide) {
                for(int n=0;n<5;n++) {
                    double p=w*(.52+.09*n+.048*Math.Sin(t*.4+n*.54));
                    var b=Paint.Linear(Paint.A(art.Accent,.080),Paint.A(art.Accent,0));
                    d.DrawGeometry(b,null,Paint.Polygon(new Point(p,0),new Point(p+w*.034,0),new Point(p-.24*w,h),new Point(p-.44*w,h)));
                }
            }
            if(art.Host==Host.Orbit) Meteors(d,w,h,t,.72);
            double scale=Math.Max(.7,Math.Min(1.58,Math.Sqrt(w*h/500000)));
            Paint.Dust(d,art,w,h,t,header?46:96,.83,scale);
            if(actorHeight>0) {
                double rx=actorHeight*(art.Host==Host.Tide?.64:.48);
                Sigil(d,art,centerX,centerY,rx,t,.87);
                Paint.Bloom(d,centerX,centerY+actorHeight*.46,actorHeight*.54,actorHeight*.043,art.Accent,.49);
                Actor.Draw(d,art,centerX,centerY,actorHeight,t,motion,focusX,focusY);
            }
            d.Pop();d.Pop();
        }

        static Point EdgePoint(double x,double amount,double dir,int phase) {
            double k=x*.05;
            double y=(Math.Sin(k+phase)*3.0+Math.Sin(k*2.41)*1.94+Math.Sin(k*5.986+1)*.83);
            return new Point(x,y+dir*amount);
        }
        static void Frost(DrawingContext d,Art art,double w,double h,double t) {
            double diag=Math.Sqrt(w*w+h*h),size=diag*.62, scale=Math.Max(.65,Math.Min(2.2,diag/1400));
            double slash=Paint.Ease((t-.06)/.305),reach=Paint.Ease((t-.09)/.20);
            double open=Paint.Sat((t-.307)/.705);
            double gap=diag*(.006*reach+.69*open*open*(1.7-.7*open));
            double end=-size+size*2*slash;
            double flash=Math.Exp(-Math.Pow((t-.292)/.098,2));
            Color deep=Paint.Hex("020610");
            d.PushTransform(new TranslateTransform(w*.5,h*.47));
            d.PushTransform(new RotateTransform(-Math.Atan2(h*.80,w)*180/Math.PI));
            for(int side=-1;side<=1;side+=2) {
                var panel=new StreamGeometry();
                var seam=new StreamGeometry();
                using(var c=panel.Open())
                using(var e=seam.Open()){
                    c.BeginFigure(new Point(-size,side*diag*1.5),true,true);
                    e.BeginFigure(EdgePoint(-size,gap,side,side),false,false);
                    for(int n=0;n<=136;n++) {
                        double x=-size+2*size*n/136;
                        double wg=x>=end?0:gap*(.94+.08*Paint.R(n+241*side)*reach);
                        Point pt=EdgePoint(x,wg,side,0);
                        if(x<=end)pt.Y+=side*Paint.R(43+n*side)*scale*11*reach;
                        c.LineTo(pt,true,false);
                        if(x<=end)e.LineTo(pt,true,false);
                    }
                    c.LineTo(new Point(size,side*diag*1.5),true,false);
                }
                var b=Paint.Linear(side==1?Paint.Hex("081934"):deep,side==1?deep:Paint.Hex("0b1932"));
                d.DrawGeometry(b,null,panel);
                if(t>.075 && open<1) {
                    d.PushClip(panel);
                    // A glacial lip catches the light differently on each triangular face.
                    for(int k=0;k<42;k++) {
                        double px=-size+size*2*k/42.0;
                        if(px>end)break;
                        double b0=Paint.R(937+k+side*42);
                        double py=side*gap;
                        double thick=side*(10+37*b0)*scale*reach;
                        Point a=new Point(px,py-side*scale*24);
                        Point b1=new Point(px+size*.052,py);
                        Point c=new Point(px+(b0-.2)*size*.065,py+thick);
                        double k0=(.04+.15*b0)*(1-open)*reach;
                        d.DrawGeometry(Paint.B(art.Accent,k0),null,Paint.Polygon(a,b1,c));
                        d.DrawLine(Paint.P(art.Accent,scale*.75,k0*1.8),b1,c);
                    }
                    // Secondary forks break from the main cut and retreat with each ice sheet.
                    for(int k=0;k<17;k++) {
                        double x=(Paint.R(k+92*side)*2-1)*size;
                        if(x>end) continue;
                        double q=Paint.Ease((t-.105-.144*Paint.R(k+30))/.16);
                        double length=(.06+.26*Paint.R(912+k*side))*h*q;
                        Point p=new Point(x,side*gap);
                        double dx=side*(Paint.R(k+33)*1.8-1);
                        for(int j=0;j<5;j++){
                            double rise=length*(.09+Paint.R(j*37+k)*.22);
                            Point dest=new Point(p.X+rise*(dx+Paint.R(k+j*99)-.42),p.Y+rise*side);
                            double a=(1-j*.16)*(.24+.43*flash);
                            d.DrawLine(Paint.P(art.Glow,scale*5,a*.18),p,dest);
                            d.DrawLine(Paint.P(art.Accent,scale*(1.14-.15*j),a),p,dest);
                            if(j==2) d.DrawLine(Paint.P(Colors.White,.7,a*.55),dest,new Point(dest.X-dx*rise*1.8,dest.Y+rise*side));
                            p=dest;
                        }
                    }
                    d.Pop();
                    d.DrawGeometry(null,Paint.P(art.Glow,32*scale,.09+.075*flash),seam);
                    d.DrawGeometry(null,Paint.P(art.Glow,11*scale,.29+.18*flash),seam);
                    d.DrawGeometry(null,Paint.P(art.Accent,4*scale,.92),seam);
                    d.DrawGeometry(null,Paint.P(Colors.White,1.45*scale,.88),seam);
                }
            }
            double hot=(1-Paint.Ease((t-.265)/.29))*reach;
            if(hot>0){
                Paint.Bloom(d,0,0,size*1.7,24*scale,art.Accent,.74*hot);
                Paint.Bloom(d,0,0,size,110*scale,art.Glow,.42*hot);
                d.DrawLine(Paint.P(Colors.White,scale*3.1,hot),new Point(-size,0),new Point(end,0));
                Paint.Bloom(d,end,0,h*.43,h*.22,art.Accent,hot);
                Paint.Star(d,new Point(end,0),.071*h,Colors.White,hot,17);
                d.DrawGeometry(Paint.B(Colors.White,hot),null,Paint.Polygon(
                    new Point(end-h*.31,0),new Point(end,-scale*3),new Point(end+h*.24,0),new Point(end,scale*3)));
                d.DrawLine(Paint.P(Colors.White,scale*1.12,hot),new Point(end-h*.052,-h*.19),new Point(end+h*.052,h*.19));
                for(int k=0;k<17;k++) {
                    double v=Paint.R(84+k);
                    Point near=new Point(end-v*size*.6,(k%2==0?-1:1)*scale*(v*27+1));
                    Point far=new Point(near.X-size*(.014+.16*Paint.R(35*k)),near.Y+scale*(Paint.R(k+71)*2-1)*13);
                    d.DrawLine(Paint.P(art.Accent,scale*(1.35-v),hot*(.99-.7*v)),near,far);
                }
            }
            d.Pop();d.Pop();
            Paint.Bloom(d,w*.5,h*.47,diag*.56,h*.57,art.Accent,flash*.33);
            for(int k=0;k<94;k++){
                double a=Paint.Sat((t-.301-Paint.R(k+247)*.235)/(.56+Paint.R(k+866)*.51));
                if(a<=0||a>=1)continue;
                double u=Paint.R(k+231), side=k%2==0?-1:1;
                double depth=.34+Paint.R(k*5+18);
                double y=h*(.87-.8*u+side*(a*1.40-.45*a*a)*depth+.18*a*a);
                double x=w*(u+side*.19*depth*a+(.5-Paint.R(471+k))*.36*a);
                double bs=scale*(2+Math.Pow(Paint.R(k+47),4)*29)*(1+a*.7);
                double alpha=(1-a*a)*.89;
                if(k%4==0) {
                    d.DrawLine(Paint.P(art.Accent,scale*1.1,alpha),new Point(x,y),new Point(x-side*bs*.73,y-side*bs*2.2));
                } else Paint.Shard(d,new Point(x,y),bs,k*14+a*4.35,a*12+k,art,alpha);
            }
        }

        static void Tide(DrawingContext d,Art art,double w,double h,double t) {
            double f=Paint.Sat((t-.04)/.93);
            double power=Math.Sin(f*Math.PI);
            double level=h*(1.04-1.18*Paint.Ease(f));
            for(int z=2;z>=0;z--) {
                var bg=Paint.Linear(z==0?Paint.Hex("020e22"):art.Glow,z==0?Paint.Hex("073e66"):art.Accent);
                var wave=new StreamGeometry();
                using(var c=wave.Open()){
                    c.BeginFigure(new Point(-w*.05,-h),true,true);
                    for(int i=-3;i<=147;i++) {
                        double u=i/144.0,v=u*Paint.Tau;
                        double crest=power*h*(.074*Math.Sin(v*1.7+t*6+z*.45)+.032*Math.Sin(v*3.5+t*7)+.012*Math.Cos(11*v-t*10)+.065*Math.Abs(u-.55));
                        c.LineTo(new Point(w*u,level+crest+z*power*h*.043),true,false);
                    }
                    c.LineTo(new Point(w*1.05,-h),true,false);
                }
                d.PushOpacity(z==0?1:.40);
                d.DrawGeometry(bg,Paint.P(art.Accent,(4-z)*1.35,.8),wave);
                d.Pop();
            }
            for(int j=0;j<44;j++){
                double u=Paint.R(492+j),v=u*Paint.Tau;
                double crest=power*h*(.074*Math.Sin(v*1.7+t*6)+.032*Math.Sin(v*3.5+t*7)+.012*Math.Cos(11*v-t*10)+.065*Math.Abs(u-.55));
                double hop=Paint.F(Paint.R(j*88)+t*1.93);
                double r=power*(1+Paint.R(197+j)*4)*Math.Min(2.1,h/460);
                Point p=new Point(w*u+hop*12,level+crest+power*h*.063*4*hop*(1-hop));
                double opacity=power*(1-hop)*.93;
                d.DrawEllipse(Paint.B(Colors.White,opacity),null,p,r,r*.82);
            }
            for(int j=1;j<=81;j++){
                double a=Paint.Sat((t-.12-.57*Paint.R(133+j))/1.04);
                if(a==0||a>=1)continue;
                double x=w*Paint.R(j+72)+Math.Sin(j*91+t*6)*a*17;
                double y=h*(1.06-Paint.Out(a*.48)*(.7+.65*Paint.R(j*4)));
                double r=Math.Max(1,h*(.004+.020*Math.Pow(Paint.R(41+j),2)))*(1+.32*a);
                Paint.Bubble(d,new Point(x,y),r,art,(1-a*a)*.91);
            }
            Paint.Bloom(d,w*.55,level,w*.8,h*.15,art.Accent,.54*power);
        }

        static void Meteors(DrawingContext d,double w,double h,double t,double strength) {
            for(int i=0;i<10;i++) {
                double a=Paint.F(t*.165+Paint.R(i*67+99))*3.5;
                if(a>1)continue;
                double x=w*(Paint.R(i*79)+.32-a*.74), y=h*(Paint.R(i*6)*.42-.1+a*.40);
                double k=Math.Sin(a*Math.PI)*strength;
                Paint.Star(d,new Point(x,y),h*.006,Colors.White,k,13);
                var b=Paint.Linear(Paint.A(Colors.White,k),Paint.A(Paint.Hex("f6a5ff"),0),false);
                d.DrawGeometry(b,null,Paint.Polygon(new Point(x,y-1),new Point(x+w*.19,y-h*.103),new Point(x,y+1)));
            }
        }

        static void Orbit(DrawingContext d,Art art,double w,double h,double t) {
            double r=Math.Sqrt(w*w+h*h)*.61;
            double a=Paint.Sat((t-.045)/.98);
            double size=Math.Max(0,(a*a+.038*Math.Sin(a*Math.PI)))*r;
            Point p=new Point(w/2,h*.46);
            if(a<1) {
                var aperture=new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(0,0,w,h)),new EllipseGeometry(p,size,size));
                d.DrawGeometry(Paint.Linear(Paint.Hex("0b0724"),Paint.Hex("1f133d")),null,aperture);
                d.DrawEllipse(null,Paint.P(art.Glow,36,.29),p,size,size);
                d.DrawEllipse(null,Paint.P(art.Accent,6,.83),p,size,size);
                d.DrawEllipse(null,Paint.P(Colors.White,1.5,.90),p,size+2,size+2);
                Sigil(d,art,p.X,p.Y,size+14,t*13,.83);
                d.PushTransform(new RotateTransform(-19,p.X,p.Y));
                d.DrawEllipse(null,Paint.P(Paint.Hex("ffcf94"),1.12,.86),p,size*1.62,size*.47);
                for(int j=0;j<3;j++) {
                    double theta=t*4+j*Paint.Tau/3;
                    Point q=new Point(p.X+size*1.62*Math.Cos(theta),p.Y+size*.47*Math.Sin(theta));
                    Paint.Bloom(d,q.X,q.Y,28,28,Paint.Hex("ffbe72"),.67);
                    Paint.Star(d,q,8+size*.02,Colors.White,.93,19);
                }
                d.Pop();
            }
            for(int k=0;k<50;k++){
                double q=Paint.Sat((t-.06-Paint.R(k+478)*.27)/1.04);
                if(q<=0||q>=1)continue;
                double theta=Paint.R(92+k)*Paint.Tau+q*.54;
                double dist=r*(q*q+.02)*(.30+Paint.R(714+k));
                Point star=new Point(p.X+Math.Cos(theta)*dist,p.Y+Math.Sin(theta)*dist);
                double power=Math.Sin(Math.PI*q);
                Color c=k%4==0?Paint.Hex("ffcd71"):art.Accent;
                Paint.Star(d,star,h*(.005+Paint.R(k+79)*.024)*power,c,power,theta*34);
                if(k%3==0) Paint.Bloom(d,star.X,star.Y,h*.043,h*.043,c,.62*power);
            }
            Paint.Bloom(d,p.X,p.Y,w*.46,h*.285,art.Glow,.34*Math.Sin(a*Math.PI));
            Meteors(d,w,h,t*2,.83);
        }
        public static void Intro(DrawingContext d,Art art,Rect box,double t,bool showcase=false) {
            if(t<0||t>=Duration||box.Width<1||box.Height<1)return;
            double opacity=showcase?1:1-Paint.Ease((t-1.29)/.59);
            d.PushTransform(new TranslateTransform(box.X,box.Y));
            Rect viewport=new Rect(0,0,box.Width,box.Height);
            d.PushClip(new RectangleGeometry(viewport));
            d.PushOpacity(opacity);
            double w=box.Width,h=box.Height;
            double entrance=Paint.Out((t-.305)/.76);
            double actor=Math.Min(h*.745,w*(art.Host==Host.Tide?.55:.71))*(.70+entrance*.30);
            double settle=showcase?Paint.Ease((t-1.0)/.78):0;
            actor+=(Math.Min(h*.76,w*.5)-actor)*settle;
            World(d,art,viewport,t,actor,w*.5,h*(.462+.033*settle+.155*(1-entrance)),1,0,0,false,1.18-.18*entrance);
            if(art.Host==Host.Frost) Frost(d,art,w,h,t);
            else if(art.Host==Host.Tide) Tide(d,art,w,h,t);
            else Orbit(d,art,w,h,t);
            d.Pop();d.Pop();d.Pop();
        }
    }
}
