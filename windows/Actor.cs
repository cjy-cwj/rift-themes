using System;
using System.Windows;
using System.Windows.Media;
using System.Collections.Generic;

namespace Rift {
    internal static class Actor {
        // Original ink and eyelid paths are in independent 3x close-up coordinate systems.
        // Every pose is drawn on top of the illustration; hair and horns keep their outlines.
        static readonly string[][] Eyes = {
          new[] {
            "M77,326 Q117,318 141,257 L125,246 L154,247 L166,234 L150,223 Q238,200 316,269 Q336,312 331,359 Q265,425 188,370 L134,340 Z M454,221 Q466,171 477,154 L463,142 Q480,148 510,123 Q554,104 586,101 L614,83 L617,102 Q670,115 703,87 L690,114 Q730,136 765,124 L730,155 Q684,248 640,269 Q564,300 505,260 Z",
            "M115,314 Q205,380 320,326 Q237,405 148,343 L113,340 L128,334 L96,315 Z M474,228 Q614,271 697,175 L688,193 L731,169 L708,201 L719,202 Q580,307 474,228 Z" },
          new[] {
            "M83,378 L111,356 L102,314 L130,305 L119,272 L148,277 L143,242 Q219,221 281,298 Q304,343 300,417 Q289,454 234,463 Q188,461 140,408 Z M442,249 Q452,207 472,178 L452,173 L480,167 L454,157 L483,145 Q599,83 701,170 L741,191 L768,204 L732,229 Q695,344 591,371 Q504,393 461,288 Z",
            "M100,365 L136,357 L120,343 Q198,276 283,391 Q192,306 150,384 L125,393 Z M456,288 Q538,198 676,251 L699,241 L685,262 L730,251 L684,291 Q555,222 456,288 Z" },
          new[] {
            "M123,334 L164,317 L136,295 L161,282 L155,256 L199,251 L181,229 Q291,224 343,296 Q365,351 319,382 Q241,442 175,364 Z M461,216 L492,196 L483,157 L518,163 L509,129 Q557,148 581,120 L618,115 L641,87 L637,127 Q692,124 758,93 L741,137 L795,118 L767,151 L737,210 Q707,283 630,295 Q526,323 461,216 Z",
            "M132,328 L171,326 L166,301 Q251,392 332,333 Q271,410 197,358 L165,353 Z M484,237 Q606,298 733,184 L716,207 L757,193 L707,236 Q595,321 484,237 Z" }
        };
        static readonly Point[] Origins={new Point(446,264),new Point(389,198),new Point(458,250)};
        static readonly Point[] Stars={new Point(282,361),new Point(620,176),new Point(246,271)};
        static readonly int[] BaseWidth={1254,1536,1254};
        // Each joint has two overlapping ink regions. Anchor the seam at the narrow
        // part of the silhouette so a rotating fin never peels away from the body.
        static void Illustration(DrawingContext d,Art art,double time,double intensity) {
            if(art.Host==Host.Orbit) {
                d.DrawImage(art.Actor,new Rect(0,0,1254,1254));
                return;
            }
            bool ice=art.Host==Host.Frost;
            Rect sheet=ice?new Rect(0,0,1254,1254):new Rect(0,0,1536,1024);
            if(intensity<=0) {d.DrawImage(art.Actor,sheet);return;}
            double swing=ice?3.25*Math.Sin(time*1.83+.6)+.63*Math.Sin(time*3.66):
                .7+4.84*Math.Sin(time*1.76-.38)+1.17*Math.Sin(time*3.52);
            d.PushTransform(ice?new RotateTransform(swing*intensity,777,1120):new RotateTransform(swing*intensity,1190,675));
            d.PushClip(ice?Paint.Shape("M470 1019H789V1254H470Z"):Paint.Shape("M1085 0H1536V787L1238 723L1156 650L1100 613L1071 487L1085 418Z"));
            d.DrawImage(art.Actor,sheet);
            d.Pop();d.Pop();
            d.PushClip(ice?Paint.Shape("M0 0H1254V1254H766V1019H470V1254H0Z"):Paint.Shape("M0 0H1085V418L1071 487L1100 613L1162 636L1244 707L1536 787V1024H0Z"));
            d.DrawImage(art.Actor,sheet);
            d.Pop();
            if(!ice) {
                double wink=Math.Abs(Paint.F((time+.17)/8.6)-.318);
                if(wink<.04) {
                    d.PushOpacity(Paint.Ease((.04-wink)/.012));
                    var blue=new LinearGradientBrush(Paint.Hex("4b6cbc"),Paint.Hex("658ed8"),new Point(1,0),new Point(0,.84));
                    d.DrawEllipse(blue,null,new Point(473,665),36,37);
                    d.DrawGeometry(Paint.Brush("1c2043"),null,Paint.Shape("M443 670Q469 619 503 667Q468 642 443 670"));
                    d.Pop();
                }
            }
        }
        static readonly string[] Skin={"fff1ec","ffe5d2","ffdbda"},Blush={"ffd8d6","ffcdae","ffb8c5"},Lash={"22123f","35151d","260e2d"};
        static void Lids(DrawingContext d,Art art,double t) {
            double phase=Paint.F((t+2.72)/5.97)*5.97;
            double blink=Math.Min(Math.Abs(phase-3.95),Math.Abs(phase-1.25));
            if(phase>4.25)blink=Math.Min(blink,Math.Abs(phase-4.37)+.022);
            if(blink>.103)return;
            int id=(int)art.Host;
            d.PushOpacity(Paint.Ease((.103-blink)/.043));
            d.PushTransform(new TranslateTransform(Origins[id].X,Origins[id].Y));
            d.PushTransform(new ScaleTransform(1.0/3,1.0/3));
            d.DrawGeometry(Paint.Linear(Paint.Hex(Skin[id]),Paint.Hex(Blush[id])),null,Paint.Shape(Eyes[id][0]));
            d.DrawGeometry(Paint.Brush(Lash[id]),null,Paint.Shape(Eyes[id][1]));
            d.Pop();d.Pop();d.Pop();
        }
        internal static void Draw(DrawingContext d,Art art,double x,double y,double height,double time,double intensity,double pointerX=0,double pointerY=0,bool satellites=true,bool sparkle=true) {
            int i=(int)art.Host;
            double beat=time*(i==1?1.64:1.37);
            double bob=Math.Sin(beat)*.022*height*intensity;
            double angle=(Math.Sin(beat*.75)*1.6+pointerX*2.0)*intensity;
            double w=height*art.Aspect, scale=w/BaseWidth[i];
            x+=pointerX*height*.042*intensity;
            y+=bob+pointerY*height*.022*intensity;
            if(sparkle){
                Paint.Bloom(d,x,y-height*.07,w*.87,height*.78,art.Glow,.48);
                Paint.Bloom(d,x,y+height*.29,w*.56,height*.13,art.Accent,.19);
            }
            d.PushTransform(new TranslateTransform(x,y));
            // Separate orbital paths in front of and behind the sprite.
            if(satellites)Satellites(d,art,time,height,false);
            d.PushTransform(new RotateTransform(angle));
            d.PushTransform(new TranslateTransform(-w*.5,-height*.5));
            d.PushTransform(new ScaleTransform(scale,scale));
            Illustration(d,art,time,intensity);
            if(intensity>.01)Lids(d,art,time);
            if(sparkle)Glimmer(d,art,time,i);
            d.Pop();d.Pop();d.Pop();
            if(satellites)Satellites(d,art,time,height,true);
            d.Pop();
        }
        static void Glimmer(DrawingContext d,Art art,double time,int i) {
            double pulse=Math.Pow(.5+.5*Math.Cos(time*2.36+.2),3);
            Point p=Stars[i];
            Color c=i==2?Paint.Hex("ffb950"):art.Accent;
            double size=i==1?26:79;
            Paint.Bloom(d,p.X,p.Y,size*1.62,size*1.62,c,.16+.44*pulse);
            Paint.Star(d,p,size*(.56+.96*pulse),Colors.White,.4+.6*pulse,time*18);
            Paint.Star(d,p,size*.54,c,.95,time*18+45);
            if(i==0) {
                for(int j=0;j<7;j++) {
                    double a=time*1.23+j*Paint.Tau/7;
                    Point flake=new Point(p.X+Math.Cos(a)*119,p.Y+Math.Sin(a)*42-40+Math.Cos(a)*30);
                    Paint.Star(d,flake,(j%2==0?12:6)+pulse*4,Colors.White,.8,a*33);
                }
            } else if(i==1) {
                for(int j=0;j<3;j++) {
                    double age=Paint.F(time*.42+j/3.0);
                    Paint.Bubble(d,new Point(181-130*age+24*Math.Sin(age*9+j),629-age*423),13+age*14,art,Math.Sin(age*Math.PI)*.8);
                }
            } else {
                double shine=Math.Pow(.5+.5*Math.Sin(time*2.28-.67),4);
                Paint.Star(d,new Point(765,256),8+shine*39,Paint.Hex("ffe597"),.33+.64*shine,time*24);
                for(int j=0;j<3;j++){
                    double f=Paint.F(time*.28+j*.333);
                    Point mote=new Point(p.X-75+f*144,p.Y-91*Math.Sin(f*Math.PI)-7);
                    Paint.Star(d,mote,5+f*11,Paint.Hex("ffcc73"),.9*Math.Sin(f*Math.PI),time*40);
                }
            }
        }
        static void Satellites(DrawingContext d,Art art,double t,double h,bool front) {
            double radius=h*(art.Host==Host.Tide?.89:.61);
            for(int n=0;n<9;n++){
                double theta=n*Paint.Tau/9+t*.425;
                double z=Math.Sin(theta);
                if((z>0)!=front)continue;
                Point p=new Point(Math.Cos(theta)*radius, h*(z*.36-.11*Math.Cos(theta)+.06*Math.Sin(1.81*t+n)));
                double size=(.044+.011*z)*h*(n%3==0?.93:.56);
                double alpha=(front?.78:.37)*(.55+.45*Math.Abs(Math.Cos(theta)));
                if(art.Host==Host.Frost) Paint.Shard(d,p,size,.35*Math.Sin(theta*3)+theta,theta*4,art,alpha);
                if(art.Host==Host.Tide) Paint.Bubble(d,p,size*.62,art,alpha);
                if(art.Host==Host.Orbit) Paint.Star(d,p,size,Paint.Hex("ffdd88"),alpha,theta*40);
            }
        }
    }
}
