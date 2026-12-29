using System;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Rift {
    // All measurements are physical client pixels. Never request a value, accessible name,
    // text range, document, screenshot or input action from a host application.
    internal enum Host { None = -1, Frost = 0, Tide = 1, Orbit = 2 }
    // Windows recycles both HWNDs and process IDs. Start time disambiguates two
    // actual launches, even if one immediately reuses the other's identifiers.
    internal struct AppRun : IEquatable<AppRun> {
        internal readonly Host App;
        internal readonly int Pid;
        internal readonly long BornUtc;
        internal AppRun(Host app,int pid,long bornUtc){App=app;Pid=pid;BornUtc=bornUtc;}
        internal bool Valid {get{return Pid>0&&App!=Host.None&&BornUtc>0;}}
        public bool Equals(AppRun other){return App==other.App&&Pid==other.Pid&&BornUtc==other.BornUtc;}
        public override bool Equals(object other){return other is AppRun&&Equals((AppRun)other);}
        public override int GetHashCode(){return ((int)App*397)^Pid^BornUtc.GetHashCode();}
    }
    internal static class Native {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Box { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)]
        internal struct XY { public int X, Y; }
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out Box r);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref XY p);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, int type);
        [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int count);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int ht, uint flags);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hwnd, int offset);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hwnd, int offset, int style);
        [DllImport("user32.dll")] public static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out XY p);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);
        internal static bool OnDesktop(IntPtr hwnd) {
            int cloaked;
            return hwnd!=IntPtr.Zero && IsWindowVisible(hwnd) && !IsIconic(hwnd) &&
                (DwmGetWindowAttribute(hwnd,14,out cloaked,4)!=0 || cloaked==0);
        }
        internal static double Scale(IntPtr hwnd) {
            return Math.Max(1.0, GetDpiForWindow(hwnd)/96.0);
        }
        internal static Rect Bounds(IntPtr hwnd) {
            XY p = new XY();
            Box b;
            if (!GetClientRect(hwnd,out b) || !ClientToScreen(hwnd,ref p)) return Rect.Empty;
            return new Rect(p.X,p.Y,Math.Max(b.R,0),Math.Max(b.B,0));
        }
        internal static bool BelongsTo(IntPtr hwnd,int pid) {
            int actual;
            return pid>0 && GetWindowThreadProcessId(hwnd,out actual)!=0 && actual==pid;
        }
        internal static AppRun Identify(IntPtr hwnd) {
            AppRun none=default(AppRun);
            if (hwnd==IntPtr.Zero || GetWindow(hwnd,4)!=IntPtr.Zero) return none;
            StringBuilder cls = new StringBuilder(128);
            if(GetClassName(hwnd,cls,128)==0 || !cls.ToString().StartsWith("Chrome_WidgetWin_",StringComparison.Ordinal)) return none;
            int id;
            if(GetWindowThreadProcessId(hwnd,out id)==0||id<=0)return none;
            try {
                using (Process proc=Process.GetProcessById(id)) {
                    string name=proc.ProcessName.ToLowerInvariant();
                    Host app;
                    if(name=="deepseek harness")app=Host.Tide;
                    else if(name=="antigravity")app=Host.Orbit;
                    else if(name=="codex" || name=="chatgpt") {
                        string path=proc.MainModule.FileName;
                        if (name=="chatgpt" && path.IndexOf(@"\OpenAI.Codex_",StringComparison.OrdinalIgnoreCase)<0) return none;
                        if (path.EndsWith(@"\resources\codex.exe",StringComparison.OrdinalIgnoreCase)) return none;
                        app=Host.Frost;
                    } else return none;
                    long birth=proc.StartTime.ToUniversalTime().Ticks;
                    if(BelongsTo(hwnd,id))return new AppRun(app,id,birth);
                }
            } catch (Exception) { }
            return none;
        }
    }

    internal sealed class HomeLayout {
        public IntPtr Window;
        public Rect Client, Editor, Band;
        public double Dpi;
        public int Edits;
        public bool Home;
        public bool Modal;
        public bool Available;
        public long Time;
        public string Error;
        public HomeLayout(IntPtr h, Rect client, double scale) {
            Window=h; Client=client; Dpi=scale; Editor=Band=Rect.Empty;
            Time=Stopwatch.GetTimestamp();
        }
        // Keep the card, greeting, title bar, side panels and all existing controls free.
        internal void Consider(Rect input) {
            if(input.IsEmpty || !Client.IntersectsWith(input))return;
            Rect q=Rect.Intersect(input,Client);
            if(q.Width<Math.Max(210*Dpi,Client.Width*.19)||q.Height<8*Dpi||q.Height>Client.Height*.34) return;
            Edits++;
            q.Offset(-Client.Left,-Client.Top);
            if(Editor.IsEmpty||q.Width>Editor.Width)Editor=q;
        }
        internal void Place() {
            if(Modal || Editor.IsEmpty || Client.Width<480*Dpi || Client.Height<410*Dpi) return;
            double w=Client.Width, h=Client.Height;
            double ratio=Editor.Top/h;
            if (Edits!=1 || ratio < .245 || ratio > .686 || Editor.Bottom>h*.79) return;
            double center=Editor.Left+Editor.Width*.5;
            if(center<w*.30 || center>w*.82)return;
            double gutter=Math.Max(0,2*center-w);
            // A viewport on the right shifts the editor left of the window's
            // centre. In a split layout use the known input lane, not a guessed
            // sidebar width. A full-width page gets the panoramic composition.
            bool split=center<w*.484 || (Editor.Width<545*Dpi&&w>2*Editor.Width);
            double span=split?Editor.Width+26*Dpi:Math.Min(1.92*Editor.Width,1536*Dpi);
            double width=Math.Min(w-gutter,span);
            double left=Math.Max(gutter,center-width/2), right=Math.Min(w,center+width/2);
            double top=52*Dpi;
            double bottom=Editor.Top-Math.Max(78*Dpi,Math.Min(112*Dpi,h*.11));
            if(bottom-top<66*Dpi || right-left<320*Dpi) return;
            // Ultra-short headers trade width for height to keep the centre
            // illustration, reflections and both side landmarks readable.
            double inset=Math.Max(0,(right-left-5.75*(bottom-top))*.5);
            left+=inset;right-=inset;
            Band=new Rect(left,top,right-left,bottom-top);
            Home=true;
        }
        // UIA is queried on an MTA worker. The foreground renderer never waits on a provider.
        public static HomeLayout Measure(IntPtr h) {
            HomeLayout m=new HomeLayout(h,Native.Bounds(h),Native.Scale(h));
            try {
                AutomationElement root=AutomationElement.FromHandle(h);
                if(root==null)return m;
                CacheRequest cache=new CacheRequest();
                cache.AutomationElementMode=AutomationElementMode.None;
                cache.TreeScope=TreeScope.Element;
                cache.Add(AutomationElement.BoundingRectangleProperty);
                cache.Add(AutomationElement.ControlTypeProperty);
                cache.Add(AutomationElement.IsOffscreenProperty);
                var query=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Edit),
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Menu),
                    new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Window));
                using(cache.Activate()) {
                    AutomationElementCollection controls=root.FindAll(TreeScope.Descendants,query);
                    foreach(AutomationElement el in controls) {
                        if(el.Cached.IsOffscreen)continue;
                        if(el.Cached.ControlType==ControlType.Edit) m.Consider(el.Cached.BoundingRectangle);
                        else if(!el.Cached.BoundingRectangle.IsEmpty && el.Cached.BoundingRectangle.Width>100) m.Modal=true;
                    }
                }
                m.Available=true;
                m.Place();
            } catch(Exception e) {m.Error=e.GetType().Name;}
            return m;
        }
        public string Report() {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "client={0}x{1} scale={2} measured={3} fields={4} modal={5} relative-editor={6} home={7} target={8} {9}",
                Client.Width, Client.Height, Dpi, Available, Edits, Modal, Editor,Home,Band,Error);
        }
    }
}
