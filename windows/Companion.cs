using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace Rift {
    internal sealed class Layer : FrameworkElement {
        internal Art Scene;
        internal WinterScene Winter;
        internal HomeStyle Design;
        internal bool Pinned;
        internal Action Rendered;
        internal bool InIntro;
        internal double T, Motion, X, Y, Alpha=1;
        protected override void OnRender(DrawingContext dc) {
            base.OnRender(dc);
            double w=ActualWidth,h=ActualHeight;
            if(Scene==null || w<1 || h<1)return;
            if(InIntro) {
                Cinema.Intro(dc,Scene,new Rect(0,0,w,h),T);
                if(Rendered!=null)Rendered();
                return;
            }
            dc.PushOpacity(Alpha);
            if(Winter!=null&&Design!=null)Winter.Draw(dc,Design,new Rect(0,0,w,h),T,Motion,X,Y,Pinned);
            dc.Pop();
        }
    }
    // A conventional transparent desktop layer. There is no input hook, app injection or
    // debugging port. The window is never activated and is hidden on foreground changes.
    internal sealed class Surface : Window {
        internal Layer Frame=new Layer();
        internal IntPtr Handle;
        Rect previous=Rect.Empty;
        public Surface() {
            WindowStyle=WindowStyle.None;
            AllowsTransparency=true; ShowInTaskbar=false; ShowActivated=false; Focusable=false; Topmost=true;
            ResizeMode=ResizeMode.NoResize; Background=Brushes.Transparent; IsHitTestVisible=false;
            WindowStartupLocation=WindowStartupLocation.Manual; Left=0;Top=0;Width=1;Height=1;
            Content=Frame;
            Handle=new WindowInteropHelper(this).EnsureHandle();
            const int ExStyle=-20, NoActivate=0x08000000, ToolWindow=0x80, Transparent=0x20;
            Native.SetWindowLong(Handle,ExStyle,Native.GetWindowLong(Handle,ExStyle)|NoActivate|ToolWindow|Transparent);
            HwndSource.FromHwnd(Handle).AddHook(Filter);
        }
        IntPtr Filter(IntPtr h,int msg,IntPtr wp,IntPtr lp,ref bool handled) {
            if(msg==0x84) {handled=true;return new IntPtr(-1);} // HTTRANSPARENT
            if(msg==0x21) {handled=true;return new IntPtr(3);}  // MA_NOACTIVATE
            return IntPtr.Zero;
        }
        public void Place(Rect physical) {
            if(physical.IsEmpty||physical.Width<4||physical.Height<4){Conceal();return;}
            bool show=!IsVisible;
            if(show)Show();
            if(show||!physical.Equals(previous)){
                // A non-activating HWND_TOP goes behind a focused Electron window on Windows 11.
                // Confine the topmost layer to the current foreground host and drop it on blur.
                if(!Native.SetWindowPos(Handle,new IntPtr(-1),(int)Math.Round(physical.Left),(int)Math.Round(physical.Top),
                    (int)Math.Round(physical.Width),(int)Math.Round(physical.Height),0x0010|0x0200|0x0040)){
                    Conceal();return;
                }
                previous=physical;
            }
        }
        public void Conceal() {
            if(IsVisible)Hide();
            previous=Rect.Empty;
        }
    }

    internal sealed class Companion : IDisposable {
        internal static readonly string Root=AppDomain.CurrentDomain.BaseDirectory;
        internal static readonly string Media=Path.Combine(Root,"media");
        internal static readonly string Base=Path.GetDirectoryName(Root.TrimEnd(Path.DirectorySeparatorChar));
        internal static readonly string Prefs=Path.Combine(Base,"motion.txt");
        internal static readonly string Flag=Path.Combine(Base,"live.txt");
        internal static readonly string StyleFile=Path.Combine(Base,HomeStyle.LocalFile);
        internal readonly Art[] Themes=new Art[3];
        internal HomeStyle Design=new HomeStyle();
        internal bool Recovery;
        WinterScene winter;
        internal WinterScene Winter {get{return winter??(winter=new WinterScene(ReadArt(Host.Frost),Media));}}
        internal readonly Playback Stats;
        internal bool Motion=true, Opening=true, Pinned=false, Home=true;
        internal bool Closing;
        internal bool[] Active={true,true,true};
        internal bool Reduce {get{return !Motion||!SystemParameters.ClientAreaAnimation||SystemParameters.HighContrast;}}
        AppRun run;
        Host Current {get{return run.Valid?run.App:Host.None;}}
        readonly OpeningPolicy launches;
        readonly DispatcherTimer poll=new DispatcherTimer();
        readonly Stopwatch watch=Stopwatch.StartNew();
        readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
        readonly Surface glass;
        readonly string initialPattern;
        ControlRoom room;
        IntPtr foreground=IntPtr.Zero;
        double lastFrame=-10, measureAt, appear=-1, fadeUntil=-1, identifyAt;
        long generation;
        bool measuring,rendering,closed,staticReady;
        HomeLayout layout;
        double Now {get{return watch.Elapsed.TotalSeconds;}}
        Art ReadArt(Host app) {
            int n=(int)app;
            if(Themes[n]==null)Themes[n]=new Art(app,Media);
            return Themes[n];
        }
        public Companion(bool initialPreview,bool diagnostics,bool signIn=false) {
            long start;
            using(var p=Process.GetCurrentProcess())start=p.StartTime.ToUniversalTime().Ticks;
            launches=new OpeningPolicy(start,signIn);
            initialPattern=File.Exists(Flag)?File.ReadAllText(Flag):"111";
            for(int i=0;i<3;i++)Active[i]=initialPattern.Length>i&&initialPattern[i]=='1';
            Read();
            try{if(File.Exists(StyleFile))Design=HomeStyle.Load(StyleFile);}
            catch(Exception){Recovery=true;}
            glass=new Surface();
            Stats=new Playback(diagnostics);
            Stats.Trace("enabled="+initialPattern+" opening="+Opening+" reduce="+Reduce+" signin="+signIn);
            glass.Frame.Rendered=delegate{Stats.Drawn(glass);};
            tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
            tray.Text="Rift Themes · 霜隙 / 潮汐 / 星轨";
            tray.MouseClick+=delegate(object o,Forms.MouseEventArgs e){if(e.Button==Forms.MouseButtons.Left)Preview(Host.Frost,false);};
            tray.Visible=true;
            BuildMenu();
            poll.Interval=TimeSpan.FromMilliseconds(120);
            poll.Tick+=delegate { try{Tick();}catch(Exception e){Stats.Trace("tick "+e.GetType().Name);Leave();} };
            poll.Start();
            if(initialPreview)Preview(Host.Frost,false);
        }
        static bool LargeEnough(IntPtr h) {
            Rect b=Native.Bounds(h);
            double s=Native.Scale(h);
            return !b.IsEmpty && b.Width>425*s && b.Height>365*s;
        }
        void Read(){
            try {
                if(!File.Exists(Prefs))return;
                var values=new HashSet<string>(File.ReadAllLines(Prefs));
                Motion=!values.Contains("still"); Opening=!values.Contains("no-intro");
                Home=!values.Contains("no-home");Pinned=values.Contains("pin");
            }catch(IOException){}
        }
        internal void Save(){
            try {
                File.WriteAllLines(Prefs,new []{Motion?"motion":"still",Opening?"intro":"no-intro",Home?"home":"no-home",Pinned?"pin":"auto"});
            }catch(IOException){}
            Leave();
            if(room!=null)room.Sync();
            BuildMenu();Tick();
        }
        internal void Apply(HomeStyle next){
            next.Save(StyleFile,false);
            Design=next.Copy();Recovery=false;
            Home=true;Pinned=false;
            Save();
        }
        static Forms.ToolStripMenuItem Option(string label,bool check,Action action){
            var item=new Forms.ToolStripMenuItem(label);item.Checked=check;
            item.Click+=delegate{action();};return item;
        }
        void BuildMenu() {
            var old=tray.ContextMenuStrip;
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add("Rift Themes · 主题与预览",null,delegate{Preview(Host.Frost,false);});
            menu.Items.Add("自定义 Codex 主页…",null,delegate{Preview(Host.Frost,false);});
            menu.Items.Add(new Forms.ToolStripSeparator());
            foreach(Host a in new[]{Host.Frost,Host.Tide,Host.Orbit}){
                Host copy=a;
                string title=new[]{"霜隙   /   Codex","潮汐   /   DSH","星轨   /   Antigravity"}[(int)a];
                menu.Items.Add("重播   "+title,null,delegate{Preview(copy,true);});
            }
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(Option("应用启动时播放一次",Opening,delegate{Opening=!Opening;Save();}));
            menu.Items.Add(Option("Codex 主页插画",Home,delegate{Home=!Home;if(!Home)Pinned=false;Save();}));
            menu.Items.Add(Option("把角色固定在 Codex 右上角",Pinned,delegate{Pinned=!Pinned;Home=true;Save();}));
            menu.Items.Add(Option("静态模式（Windows 特效）",!Motion,delegate{Motion=!Motion;Save();}));
            menu.Items.Add(Option("登录时启动",Setup.AutoStarts(),delegate{Setup.SetAuto(!Setup.AutoStarts());BuildMenu();}));
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出 Windows 特效",null,delegate{
                if(room!=null){room.Close();if(room!=null)return;}
                Closing=true;Application.Current.Shutdown();
            });
            tray.ContextMenuStrip=menu;
            if(old!=null) Application.Current.Dispatcher.BeginInvoke(new Action(old.Dispose),DispatcherPriority.Background);
        }
        internal void Preview(Host app,bool replay) {
            if(room==null) {
                room=new ControlRoom(this);room.Closed+=delegate{room=null;};
            }
            room.Switch(ReadArt(app),replay);
            if(!room.IsVisible)room.Show();
            if(room.WindowState==WindowState.Minimized)room.WindowState=WindowState.Normal;
            room.Activate();
        }
        // Hiding the drawing is separate from losing the foreground. A hidden
        // home page (for example in a conversation) must not reset the launch.
        void Conceal(bool completed=false) {
            Stats.Finish(completed);
            if(rendering){CompositionTarget.Rendering-=Frame;rendering=false;}
            if(glass.IsVisible||glass.Frame.Scene!=null) {
                glass.Conceal();
                glass.Frame.Scene=null;glass.Frame.InIntro=false;glass.Frame.Alpha=0;
                glass.Frame.X=glass.Frame.Y=0;
                glass.Frame.InvalidateVisual();
            }
            staticReady=false;
        }
        void InvalidateLayout(){
            generation++;layout=null;staticReady=false;measureAt=0;
        }
        void Leave(){
            launches.Leave();InvalidateLayout();fadeUntil=-1;
            foreground=IntPtr.Zero;run=default(AppRun);identifyAt=0;
            Conceal();
        }
        bool StillHere(){
            return !closed&&run.Valid&&Native.GetForegroundWindow()==foreground&&
                Native.BelongsTo(foreground,run.Pid)&&Native.OnDesktop(foreground);
        }
        void BeginArt(Rect target,bool intro) {
            var frame=glass.Frame;
            bool first=!glass.IsVisible||frame.InIntro!=intro;
            var scene=ReadArt(Current);
            if(!intro) {
                frame.Design=Design;frame.Winter=Winter;
                frame.Pinned=Pinned;
            }
            // Decoding a large illustration can span a focus change.
            if(!StillHere()){Leave();return;}
            // Show() can render synchronously while the new HWND is still 1x1
            // or has the previous client's size. Keep it empty until positioned.
            glass.Place(target);
            if(!glass.IsVisible||!StillHere()){Leave();return;}
            if(intro&&launches.Phase==OpeningPhase.Ready) {
                if(!LargeEnough(foreground)||!launches.Start(Now)){Leave();return;}
                Stats.Start(Current,foreground);
            }
            frame.Scene=scene;
            frame.InIntro=intro;
            if(first) {
                // A normal switch back to the same home should be immediate.
                // Fade the artwork in only on the transition from the actual intro.
                appear=!intro&&Now<fadeUntil?Now:-1;
                if(!intro)fadeUntil=-1;
                frame.T=intro?0:Reduce?0:Now;
                frame.Alpha=intro||appear<0||Reduce||Design.Still?1:0;
                frame.Motion=Reduce?0:1;
                frame.InvalidateVisual();
            }
            if((Reduce||Design.Still)&&!intro) {
                if(!staticReady) {PaintFrame();staticReady=true;}
                if(rendering){CompositionTarget.Rendering-=Frame;rendering=false;}
            } else {
                staticReady=false;
                if(!rendering){rendering=true;CompositionTarget.Rendering+=Frame;lastFrame=-1;}
            }
        }
        void Refresh(IntPtr h) {
            if(measuring||Now<measureAt)return;
            measuring=true;
            long requested=generation;
            var dispatcher=Application.Current.Dispatcher;
            ThreadPool.QueueUserWorkItem(delegate {
                HomeLayout next=null;
                try{next=HomeLayout.Measure(h);}catch(Exception){ }
                if(dispatcher.HasShutdownStarted)return;
                dispatcher.BeginInvoke(new Action(delegate{
                    measuring=false;
                    if(closed||requested!=generation||foreground!=h||Current!=Host.Frost||!StillHere())return;
                    if(next==null||layout==null||layout.Band!=next.Band)staticReady=false;
                    layout=next;
                    measureAt=Now+((next!=null&&next.Home)?.49:1.08);
                    try{Tick();}catch(Exception){Leave();}
                }));
            });
        }
        void Tick() {
            if(closed)return;
            double t=Now;
            long utc=DateTime.UtcNow.Ticks;
            if(launches.Clock(utc,t)){
                Stats.Trace("pause: discard delayed starts");
                Leave();
            }
            IntPtr h=Native.GetForegroundWindow();
            if(h==IntPtr.Zero||h==glass.Handle) {
                if(foreground!=IntPtr.Zero)Leave();
                return;
            }
            if(h!=foreground||(run.Valid&&!Native.BelongsTo(h,run.Pid))){
                Leave();foreground=h;
            }
            if(!run.Valid){
                if(t<identifyAt)return;
                run=Native.Identify(h);
                if(!run.Valid){identifyAt=t+.96;return;}
            }
            if(!Active[(int)Current]||!Native.OnDesktop(h)||!LargeEnough(h)){
                if(launches.Matches(run,h))Leave();
                return;
            }

            bool first=!launches.Matches(run,h);
            var phase=launches.Observe(run,h,Opening&&!Reduce,utc,t);
            if(first)Stats.Focus(run,launches.Decision);
            if(phase==OpeningPhase.Waiting) {
                // Load during the foreground settling interval, before the first frame.
                if(first)ReadArt(Current);
                return;
            }
            Rect rect=Native.Bounds(h);
            if(rect.IsEmpty){Leave();return;}
            if(phase==OpeningPhase.Ready||launches.Playing(Now)){
                BeginArt(rect,true);
                // Give the app time to initialize before querying its layout.
                if(Current==Host.Frost&&Home&&!Pinned&&Now-launches.StartedAt>Cinema.Duration-.48)Refresh(h);
                return;
            }
            if(glass.Frame.InIntro){
                bool done=Now-launches.StartedAt>=Cinema.Duration;
                Conceal(done);
                if(done)fadeUntil=Now+.7;
            }
            if(Current!=Host.Frost||!Home||SystemParameters.HighContrast||(Pinned&&Design.Hero==Figure.None)){
                Conceal();return;
            }
            if(Pinned) {
                double size=Math.Min(rect.Width*.18,159*Native.Scale(h));
                BeginArt(new Rect(rect.Right-size*1.56,rect.Top+58*Native.Scale(h),size*1.53,size),false);
                return;
            }
            Refresh(h);
            if(layout==null || !layout.Home || layout.Window!=h || layout.Client.Size!=rect.Size ||
                    (Stopwatch.GetTimestamp()-layout.Time)/(double)Stopwatch.Frequency>2.5){Conceal();return;}
            Rect band=layout.Band;band.Offset(rect.Left,rect.Top);BeginArt(band,false);
        }
        void Frame(object o,EventArgs e) {
            try {
                // The frame callback can observe a shorter focus loss than the
                // poll timer. Cancel immediately; it can never resume on refocus.
                if(!StillHere()){Leave();return;}
                double now=Now;
                if(glass.Frame.InIntro&&(!launches.Playing(now)||!Opening||Reduce)){Tick();return;}
                bool battery=!glass.Frame.InIntro&&Forms.SystemInformation.PowerStatus.PowerLineStatus==Forms.PowerLineStatus.Offline;
                if(now-lastFrame<(glass.Frame.InIntro?.014:battery?.075:.038))return;
                PaintFrame();lastFrame=now;
            }catch(Exception ex){Stats.Trace("frame "+ex.GetType().Name);Leave();}
        }
        void PaintFrame() {
            Layer frame=glass.Frame;
            double elapsed=Now;
            frame.T=frame.InIntro?elapsed-launches.StartedAt:Reduce?0:elapsed;
            frame.Motion=Reduce?0:1;
            frame.Alpha=Reduce||Design.Still||appear<0?1:Paint.Ease((elapsed-appear)/.36);
            if(!frame.InIntro&&!Reduce&&Design.On(Fx.Follow)) {
                Native.XY pos;
                if(Native.GetCursorPos(out pos)) {
                    Rect box=Native.Bounds(glass.Handle);
                    if(box.Width>0&&box.Height>0) {
                        double tx=2*Paint.Sat((pos.X-box.Left)/box.Width)-1;
                        double ty=2*Paint.Sat((pos.Y-box.Top)/box.Height)-1;
                        frame.X+=.11*(tx-frame.X);frame.Y+=.11*(ty-frame.Y);
                    }
                }
            }else frame.X=frame.Y=0;
            frame.InvalidateVisual();
        }
        public void Dispose(){
            if(closed)return;
            closed=true;poll.Stop();Leave();
            if(!glass.Dispatcher.HasShutdownStarted && Native.IsWindow(glass.Handle))glass.Close();
            tray.Visible=false;tray.Dispose();
        }
    }
}
