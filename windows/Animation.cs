using System;
using System.IO;
using System.IO.Compression;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Rift {
    internal sealed partial class Picture {
        // A local animation is a bounded sequence of clean, full BGRA frames.
        // Delta compression preserves alpha and never serializes GIF extensions.
        const int AnimationMagic=0x314E4152;
        const int MaxFrames=240,MaxPixels=11000000;
        readonly BitmapSource[] frames;
        readonly int[] ends;
        internal bool Animated {get{return frames!=null;}}
        Picture(BitmapSource[] sequence,int[] timestamps,byte[] data):this(sequence[0],data){
            frames=sequence;ends=timestamps;
        }
        internal BitmapSource At(double time){
            if(!Animated||time<=0)return Bitmap;
            int ms=(int)((time*1000.0)%ends[ends.Length-1]);
            int i=Array.BinarySearch(ends,ms);
            return frames[i>=0?i+1:~i];
        }
        static BitmapSource PixelFrame(int w,int h,byte[] raw) {
            var b=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,raw,w*4);
            b.Freeze();return b;
        }
        static void CheckFrames(int width,int height,int count) {
            if(count<2||count>MaxFrames||width<1||height<1||width>3200||height>3200||
                (long)width*height*count>MaxPixels)throw new InvalidDataException("动图过大，请使用不超过 240 帧的 GIF。");
        }
        static int Query(BitmapMetadata metadata,string key){
            return metadata==null?0:Convert.ToInt32(metadata.GetQuery(key));
        }
        static Picture ImportGif(GifBitmapDecoder gif,bool hero) {
            int n=gif.Frames.Count;
            if(n>MaxFrames)throw new InvalidDataException("动图太长，请选用不超过 240 帧的 GIF。");
            var global=gif.Metadata as BitmapMetadata;
            int sw=Query(global,"/logscrdesc/Width"),sh=Query(global,"/logscrdesc/Height");
            if(sw<1||sh<1||(long)sw*sh>12000000||(long)sw*sh*n>200000000)
                throw new InvalidDataException("GIF 解码尺寸过大，请减小分辨率或帧数。");
            double scale=Math.Min(1,Math.Min((hero?1600.0:3200)/Math.Max(sw,sh),Math.Sqrt(MaxPixels/((double)sw*sh*n))));
            int w=Math.Max(1,(int)(sw*scale)),h=Math.Max(1,(int)(sh*scale));
            CheckFrames(w,h,n);
            var ends=new int[n];var sequence=new BitmapSource[n];
            for(int i=0;i<n;i++){
                var md=gif.Frames[i].Metadata as BitmapMetadata;
                int ticks=Query(md,"/grctlext/Delay");
                ends[i]=(i==0?0:ends[i-1])+(ticks<2?100:Math.Min(60000,ticks*10));
            }
            var canvas=new byte[sw*sh*4];
            var raw=new byte[w*h*4];var previous=new byte[raw.Length];var delta=new byte[raw.Length];
            using(var data=new MemoryStream()){
                using(var header=new BinaryWriter(data,Package.Utf8,true)){
                    header.Write(AnimationMagic);header.Write(w);header.Write(h);header.Write(n);
                    foreach(int end in ends)header.Write(end);
                }
                using(var zipper=new DeflateStream(data,CompressionLevel.Fastest,true)){
                    for(int i=0;i<n;i++){
                        var frame=gif.Frames[i];
                        var md=frame.Metadata as BitmapMetadata;
                        int left=Query(md,"/imgdesc/Left"),top=Query(md,"/imgdesc/Top");
                        int disposal=Query(md,"/grctlext/Disposal");
                        int fw=frame.PixelWidth,fh=frame.PixelHeight;
                        if(left<0||top<0||fw<1||fh<1||fw>sw-left||fh>sh-top)
                            throw new InvalidDataException("GIF 帧超出了画布。");
                        // WIC exposes local rectangles. Transparent pixels retain the
                        // previous canvas. Dispose only after capturing the full frame.
                        var saved=disposal==3?(byte[])canvas.Clone():null;
                        var patch=new byte[fw*fh*4];
                        var bgra=new FormatConvertedBitmap(frame,PixelFormats.Bgra32,null,0);
                        bgra.CopyPixels(patch,fw*4,0);
                        for(int row=0;row<fh;row++){
                            int start=((row+top)*sw+left)*4;
                            for(int j=0;j<fw;j++){
                                int f=(row*fw+j)*4,p=start+j*4;
                                if(patch[f+3]==0)continue;
                                canvas[p]=patch[f];canvas[p+1]=patch[f+1];canvas[p+2]=patch[f+2];canvas[p+3]=255;
                            }
                        }
                        if(w==sw&&h==sh)Buffer.BlockCopy(canvas,0,raw,0,raw.Length);
                        else {
                            var resized=new TransformedBitmap(PixelFrame(sw,sh,canvas),new ScaleTransform((double)w/sw,(double)h/sh));
                            resized.CopyPixels(raw,w*4,0);
                        }
                        sequence[i]=PixelFrame(w,h,raw);
                        for(int j=0;j<raw.Length;j++)delta[j]=(byte)(raw[j]^previous[j]);
                        zipper.Write(delta,0,delta.Length);
                        byte[] swap=previous;previous=raw;raw=swap;
                        if(disposal==2) {
                            for(int row=0;row<fh;row++)Array.Clear(canvas,((row+top)*sw+left)*4,fw*4);
                        } else if(disposal==3)canvas=saved;
                    }
                }
                if(data.Length>MaxBytes)throw new InvalidDataException("动图超过方案容量。");
                return new Picture(sequence,ends,data.ToArray());
            }
        }
        static Picture LoadAnimation(byte[] data) {
            using(var input=new MemoryStream(data,false))
            using(var header=new BinaryReader(input)){
                if(header.ReadInt32()!=AnimationMagic)throw new InvalidDataException("动图头无效。");
                int w=header.ReadInt32(),h=header.ReadInt32(),n=header.ReadInt32();
                CheckFrames(w,h,n);
                var frames=new BitmapSource[n];var ends=new int[n];
                int previous=0;
                for(int i=0;i<n;i++){
                    int next=header.ReadInt32();
                    if(next-previous<20||next>previous+60000||next<0)throw new InvalidDataException("动图时间无效。");
                    ends[i]=previous=next;
                }
                var delta=new byte[w*h*4];var raw=new byte[delta.Length];
                using(var zip=new DeflateStream(input,CompressionMode.Decompress)){
                    for(int i=0;i<n;i++){
                        int read=0;
                        while(read<delta.Length){
                            int k=zip.Read(delta,read,delta.Length-read);
                            if(k==0)throw new InvalidDataException("动图帧不完整。");
                            read+=k;
                        }
                        for(int j=0;j<raw.Length;j++)raw[j]^=delta[j];
                        frames[i]=PixelFrame(w,h,raw);
                    }
                    if(zip.ReadByte()!=-1)throw new InvalidDataException("动图包含额外帧。");
                }
                return new Picture(frames,ends,data);
            }
        }
    }
}
