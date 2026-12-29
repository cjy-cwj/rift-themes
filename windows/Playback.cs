using System;
using System.IO;
using System.Text;
using System.Windows;
using System.Globalization;

namespace Rift {
    // Local counters only. The opt-in trace is one small file, reset on every diagnostic run.
    // Preview playback deliberately never goes through this type.
    internal sealed class Playback {
        readonly string trace;
        readonly string[] last = {"","",""};
        int frames, width, height, first, final, gap, hostProcess;
        int samples,visible;
        bool ahead, aligned, noActivate;
        IntPtr target;
        Host host=Host.None;
        public Playback(bool diagnostics) {
            if(!diagnostics)return;
            trace=Path.Combine(Companion.Base,"opening.log");
            try { File.WriteAllText(trace,"Rift Themes 1.2 / launch decisions and frames\n",new UTF8Encoding(false)); }
            catch(Exception){trace=null;}
        }
        public string Last(Host app) {return last[(int)app];}
        public void Trace(string s) {
            if(trace==null)return;
            try {
                string line=DateTime.UtcNow.ToString("O",CultureInfo.InvariantCulture)+" "+s+"\n";
                if(File.Exists(trace)&&new FileInfo(trace).Length>16384)File.WriteAllText(trace,line);
                else File.AppendAllText(trace,line);
            }catch(Exception){}
        }
        public void Focus(AppRun run,string reason) {
            if(trace!=null)Trace("foreground="+run.App+" pid="+run.Pid+" decision="+reason);
        }
        public void Start(Host app,IntPtr h) {
            host=app;target=h;
            Native.GetWindowThreadProcessId(h,out hostProcess);
            frames=0;gap=0;first=-1;final=-1;aligned=ahead=noActivate=false;
            width=height=samples=visible=0;
            Trace("begin "+app+" pid="+hostProcess);
        }
        public void Drawn(Surface layer) {
            if(host==Host.None || !layer.IsVisible || !layer.Frame.InIntro)return;
            int time=(int)Math.Round(layer.Frame.T*1000);
            if(first<0)first=time;
            if(final>=0)gap=Math.Max(gap,time-final);
            final=time;frames++;
            if(frames==1 || frames==4 || frames%12==0) {
                Rect b=Native.Bounds(layer.Handle);
                width=(int)Math.Round(b.Width);height=(int)Math.Round(b.Height);
                bool fit=b.Equals(Native.Bounds(target)) && width>0 && height>0;
                bool fg=Native.GetForegroundWindow()==target;
                bool above=false;
                IntPtr current=layer.Handle;
                for(int n=0;n<1024 && current!=IntPtr.Zero;n++){
                    current=Native.GetWindow(current,2); // GW_HWNDNEXT toward the bottom
                    if(current==target){above=true;break;}
                }
                aligned|=fit;noActivate|=fg;ahead|=above;
                samples++;
                if(above&&fg&&fit&&Native.OnDesktop(layer.Handle))visible++;
            }
        }
        public void Finish(bool complete) {
            if(host==Host.None)return;
            bool ok=complete&&visible>0&&final>1000;
            last[(int)host]=ok ? "上次开场已播放" : "上次开场提前结束";
            if(trace!=null)try {
                Trace(String.Format(CultureInfo.InvariantCulture,
                    "host={0} process={1} complete={2} size={3}x{4} above={5} aligned={6} focus={7} frames={8} first_ms={9} last_ms={10} max_gap_ms={11} visible_samples={12}/{13}",
                    host,hostProcess,complete,width,height,ahead,aligned,noActivate,frames,first,final,gap,visible,samples));
            }catch(Exception){}
            host=Host.None;
        }
    }
}
