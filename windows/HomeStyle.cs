using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Rift {
    internal enum Scenery { Snow, Moon, Glacier, Clear, Custom }
    internal enum Figure { Dragon, Custom, None }

    [Flags] internal enum Fx {
        None=0, Snow=1, Crystals=2, Halo=4, Comets=8, Aurora=16,
        Ripples=32, Float=64, Follow=128, All=255
    }

    // Store decoded pixels, never a user's source path, file handle, URI or EXIF.
    internal sealed partial class Picture {
        public readonly BitmapSource Bitmap;
        internal readonly byte[] Pixels;
        const int MaxBytes=48*1024*1024;
        Picture(BitmapSource b,byte[] png) { Bitmap=b;Pixels=png; }
        internal static Picture Open(string path,bool hero) {
            using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
                return Decode(file,hero);
            }
        }
        static Picture Decode(Stream input,bool hero) {
            if(input.Length<=0||input.Length>MaxBytes)throw new InvalidDataException("图片大小需在 48 MB 以内。");
            var decoder=BitmapDecoder.Create(input,BitmapCreateOptions.DelayCreation,BitmapCacheOption.None);
            if(decoder.Frames.Count==0)throw new InvalidDataException("图片没有可读的画面。");
            var frame=decoder.Frames[0];
            int w=frame.PixelWidth,h=frame.PixelHeight;
            if(w<1||h<1||w>32768||h>32768||(long)w*h>64000000)
                throw new InvalidDataException("图片尺寸过大，请选用 6400 万像素以内的图片。");
            if(decoder is GifBitmapDecoder&&decoder.Frames.Count>1)
                return ImportGif((GifBitmapDecoder)decoder,hero);
            int orientation=1;
            if(decoder is JpegBitmapDecoder){
                try {
                    var md=frame.Metadata as BitmapMetadata;
                    if(md!=null)orientation=Convert.ToInt32(md.GetQuery("/app1/ifd/{ushort=274}"));
                }catch(Exception){orientation=1;}
            }
            int limit=hero?1600:3200;
            double scale=Math.Min(1,Math.Min(limit/(double)Math.Max(w,h),Math.Sqrt((hero?2560000:6000000)/(double)(w*h))));
            input.Position=0;
            var decoded=new BitmapImage();
            decoded.BeginInit();
            decoded.CacheOption=BitmapCacheOption.OnLoad;decoded.StreamSource=input;
            decoded.CreateOptions=BitmapCreateOptions.IgnoreColorProfile;
            if(scale<1){
                if(w>=h)decoded.DecodePixelWidth=Math.Max(1,(int)(w*scale));
                else decoded.DecodePixelHeight=Math.Max(1,(int)(h*scale));
            }
            decoded.EndInit();decoded.Freeze();
            BitmapSource source=decoded;
            var matrix=Matrix.Identity;
            switch(orientation){
                case 2:matrix.Scale(-1,1);break;
                case 3:matrix.Rotate(180);break;
                case 4:matrix.Scale(1,-1);break;
                case 5:matrix=new Matrix(0,1,1,0,0,0);break;
                case 6:matrix.Rotate(90);break;
                case 7:matrix=new Matrix(0,-1,-1,0,0,0);break;
                case 8:matrix.Rotate(270);break;
            }
            if(!matrix.IsIdentity)source=new TransformedBitmap(source,new MatrixTransform(matrix));
            if(source.Format!=PixelFormats.Bgra32)source=new FormatConvertedBitmap(source,PixelFormats.Bgra32,null,0);
            int stride=source.PixelWidth*4;
            var raw=new byte[stride*source.PixelHeight];source.CopyPixels(raw,stride,0);
            var clean=BitmapSource.Create(source.PixelWidth,source.PixelHeight,96,96,PixelFormats.Bgra32,null,raw,stride);
            clean.Freeze();
            // The packed file is decoded and normalized too. Exports never embed the
            // source file, which may carry location, text or other private metadata.
            using(var memory=new MemoryStream()){
                var encoder=new PngBitmapEncoder();
                encoder.Frames.Add(BitmapFrame.Create(clean));
                encoder.Save(memory);
                return new Picture(clean,memory.ToArray());
            }
        }
        internal static void Write(BinaryWriter writer,Picture p) {
            writer.Write(p==null?0:p.Pixels.Length);
            if(p!=null)writer.Write(p.Pixels);
        }
        internal static Picture Read(BinaryReader reader,bool hero) {
            int count=reader.ReadInt32();
            if(count==0)return null;
            if(count<0||count>MaxBytes||count>reader.BaseStream.Length-reader.BaseStream.Position)
                throw new InvalidDataException("方案中的图片不完整。");
            byte[] bytes=reader.ReadBytes(count);
            if(count>=4&&BitConverter.ToInt32(bytes,0)==AnimationMagic)return LoadAnimation(bytes);
            using(var data=new MemoryStream(bytes,false))return Decode(data,hero);
        }
    }

    internal sealed class HomeStyle {
        internal Scenery Sky=Scenery.Snow;
        internal Figure Hero=Figure.Dragon;
        internal Fx Effects=Fx.All;
        internal Picture Background,Portrait;
        // Positions normalized to available travel, so a scene survives DPI and aspect changes.
        internal double X=.5,Y=.5,Size=1,PanX=.5,PanY=.5,Zoom=1;
        internal double Opacity=1,Strength=1,Speed=1;
        internal bool Fit;
        internal HomeStyle Copy(){return (HomeStyle)MemberwiseClone();}
        internal bool Still {
            get {
                return Speed==0||(Effects==Fx.None&&!(Sky==Scenery.Custom&&Background.Animated)
                    &&!(Hero==Figure.Custom&&Portrait.Animated));
            }
        }
        internal bool On(Fx f){return (Effects&f)!=0;}
        internal bool Same(HomeStyle o){
            return Sky==o.Sky && Hero==o.Hero && Effects==o.Effects && Background==o.Background &&
                Portrait==o.Portrait && X==o.X && Y==o.Y && Size==o.Size && PanX==o.PanX &&
                PanY==o.PanY && Zoom==o.Zoom && Opacity==o.Opacity && Strength==o.Strength &&
                Speed==o.Speed && Fit==o.Fit;
        }
        internal void Center(bool hero) {
            if(hero){X=Y=.5;Size=1;}
            else {PanX=PanY=.5;Zoom=1;}
        }
        internal void Use(Picture pic,bool hero) {
            if(pic==null)throw new ArgumentNullException("pic");
            Center(hero);
            if(hero){Portrait=pic;Hero=Figure.Custom;}
            else {Background=pic;Sky=Scenery.Custom;Opacity=1;}
        }
        internal void Validate(){
            if(!Enum.IsDefined(typeof(Scenery),Sky)||!Enum.IsDefined(typeof(Figure),Hero)||
                (Effects&~Fx.All)!=0 || (Sky==Scenery.Custom&&Background==null) ||
                (Hero==Figure.Custom&&Portrait==null))throw new InvalidDataException("方案中的图层或特效无效。");
            foreach(double v in new[]{X,Y,PanX,PanY,Opacity})Check(v,0,1);
            Check(Size,.24,1.60);Check(Zoom,1,3);Check(Strength,0,2);Check(Speed,0,2);
        }
        static void Check(double v,double min,double max){
            if(!(v>=min&&v<=max))throw new InvalidDataException("方案中的参数超出了可用范围。");
        }
        internal const string LocalFile="home.rift";
        const int Magic=0x54464952; // RIFT
        internal void Save(string path,bool portable) {
            Validate();
            using(var data=new MemoryStream())
            using(var w=new BinaryWriter(data)){
                w.Write(Magic);w.Write(1);
                w.Write((int)Sky);w.Write((int)Hero);w.Write((int)Effects);w.Write(Fit);
                foreach(double value in new[]{X,Y,Size,PanX,PanY,Zoom,Opacity,Strength,Speed})w.Write(value);
                // A shared preset must not leak unused private images from a previous composition.
                Picture.Write(w,portable&&Sky!=Scenery.Custom?null:Background);
                Picture.Write(w,portable&&Hero!=Figure.Custom?null:Portrait);
                w.Flush();
                Package.Write(path,data.ToArray());
            }
        }
        internal static HomeStyle Load(string path){
            using(var stream=File.OpenRead(path))
            using(var r=new BinaryReader(stream)){
                if(r.ReadInt32()!=Magic||r.ReadInt32()!=1)throw new InvalidDataException("请选择 Rift Themes 导出的主页方案。");
                var s=new HomeStyle();
                s.Sky=(Scenery)r.ReadInt32();s.Hero=(Figure)r.ReadInt32();s.Effects=(Fx)r.ReadInt32();
                s.Fit=r.ReadBoolean();
                s.X=r.ReadDouble();s.Y=r.ReadDouble();s.Size=r.ReadDouble();
                s.PanX=r.ReadDouble();s.PanY=r.ReadDouble();s.Zoom=r.ReadDouble();
                s.Opacity=r.ReadDouble();s.Strength=r.ReadDouble();s.Speed=r.ReadDouble();
                s.Background=Picture.Read(r,false);s.Portrait=Picture.Read(r,true);
                if(stream.Position!=stream.Length)throw new InvalidDataException("方案包含未识别的数据。");
                s.Validate();return s;
            }
        }
    }
}
