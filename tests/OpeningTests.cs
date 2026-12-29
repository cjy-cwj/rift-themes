using System;
using System.Collections.Generic;
using Rift;

internal static class OpeningTests {
    const long Epoch=638500000000000000;
    static long At(double seconds){return Epoch+(long)Math.Round(seconds*TimeSpan.TicksPerSecond);}
    static AppRun App(Host host,int pid,double born){return new AppRun(host,pid,At(born));}

    // Window numbers, client creation times and clock jumps are synthetic.
    // Exercise the same state machine used by the foreground poll and WPF frames.
    sealed class Session {
        internal readonly OpeningPolicy Policy;
        internal int Starts;
        internal Session(bool login=false,double start=0){Policy=new OpeningPolicy(At(start),login);}
        internal OpeningPhase Tick(AppRun run,int window,double t,bool enabled=true){
            var phase=Policy.Observe(run,new IntPtr(window),enabled,At(t),t);
            if(phase==OpeningPhase.Ready&&Policy.Start(t))Starts++;
            return Policy.Phase;
        }
        internal void Activate(AppRun run,int window,double t,bool enabled=true){
            Tick(run,window,t,enabled);Tick(run,window,t+.12,enabled);
        }
        internal void Blur(){Policy.Leave();}
    }

    internal static void Run(Action<bool,string> check) {
        foreach(Host host in new[]{Host.Frost,Host.Tide,Host.Orbit}){
            AppRun fresh=App(host,30,1);
            var s=new Session();
            check(s.Tick(fresh,10,1.6)==OpeningPhase.Waiting&&s.Starts==0,host+" waits for stable foreground");
            check(s.Tick(fresh,10,1.72)==OpeningPhase.Playing&&s.Starts==1,host+" starts once");
            check(s.Policy.Playing(1.72+Cinema.Duration-.01)&&!s.Policy.Playing(1.72+Cinema.Duration+.01),host+" opening duration");
            check(s.Tick(fresh,10,3.7)==OpeningPhase.Quiet&&!s.Policy.Start(3.7),host+" cannot restart a finished animation");
            s.Blur();s.Activate(fresh,10,4);
            check(s.Starts==1&&s.Policy.Decision=="already-seen",host+" minimize restore");
            s.Activate(fresh,11,4.3);s.Activate(fresh,12,4.6);s.Blur();s.Activate(fresh,10,5);
            check(s.Starts==1,host+" popup/new handle/desktop switch");
            for(int i=0;i<30;i++){s.Blur();s.Activate(fresh,10+i,5.3+i*.22);}
            check(s.Starts==1,host+" repeated window churn within startup interval");
            s.Blur();s.Activate(fresh,10,140);
            check(s.Starts==1&&s.Policy.Decision=="late-focus",host+" late focus after sleep");
            AppRun next=App(host,31,141);
            s.Activate(next,10,142);
            check(s.Starts==2,host+" real restart reusing window handle");
            s.Blur();s.Activate(App(host,31,143),10,144);
            check(s.Starts==3,host+" reused process id with new creation time");

            var early=new Session();
            early.Activate(fresh,11,1.4);
            early.Blur();
            check(!early.Policy.Playing(1.56),host+" one-frame focus loss cancels immediately");
            early.Activate(fresh,11,1.58);
            check(early.Starts==1&&early.Policy.Phase==OpeningPhase.Quiet,host+" interrupted intro cannot resume");
            var transient=new Session();
            transient.Tick(fresh,10,2);transient.Blur();transient.Activate(fresh,12,2.15);
            check(transient.Starts==0,host+" transient foreground cannot queue an opening");
            var off=new Session();off.Activate(fresh,10,2,false);
            off.Activate(fresh,10,2.2);off.Blur();off.Activate(fresh,12,2.5);
            check(off.Starts==0,host+" enabling animation cannot replay");
            var pause=new Session();
            pause.Activate(fresh,10,1.4);pause.Tick(fresh,10,1.72,false);
            pause.Activate(fresh,10,2);
            check(pause.Starts==1&&pause.Policy.Phase==OpeningPhase.Quiet,host+" turning motion off while playing");

            var existing=new Session(false,1.03);
            existing.Activate(fresh,40,1.22);
            check(existing.Starts==0&&existing.Policy.Decision=="existing",host+" young process predating tray");
            existing.Blur();existing.Activate(fresh,41,2.55);
            check(existing.Starts==0,host+" restarting tray while client was hidden");
            var login=new Session(true);
            login.Activate(fresh,11,2);
            login.Blur();login.Activate(fresh,55,12.9);
            check(login.Starts==0&&login.Policy.Decision=="signin-or-resume",host+" quiet login uses birth time, not first focus");
            login.Activate(App(host,32,OpeningPolicy.SignInSeconds+.1),11,13.1);
            check(login.Starts==1,host+" real start following login");
            var late=new Session();late.Activate(fresh,11,17.0);
            check(late.Starts==0,host+" never play a delayed intro from the background");
        }
        var mixed=new Session();
        AppRun frost=App(Host.Frost,101,1),tide=App(Host.Tide,102,1.1),orbit=App(Host.Orbit,103,1.2);
        mixed.Activate(frost,20,2);mixed.Activate(tide,21,2.3);mixed.Activate(orbit,22,2.6);
        mixed.Activate(frost,23,2.9);mixed.Activate(orbit,22,3.2);mixed.Activate(tide,24,3.5);
        check(mixed.Starts==3,"three hosts do not consume one another's openings");
        var slow=new Session();slow.Tick(frost,11,2);slow.Tick(frost,11,3.7);
        check(slow.Starts==0&&slow.Policy.Decision=="expired","stale candidate left by blocked dispatcher");
        var decode=new OpeningPolicy(Epoch,false);
        decode.Observe(frost,new IntPtr(7),true,At(1.7),1.7);
        decode.Observe(frost,new IntPtr(7),true,At(1.82),1.82);
        check(!decode.Start(4.5)&&!decode.Playing(4.6),"slow asset read cannot start late");

        var resume=new Session();resume.Policy.Clock(At(2),2);resume.Activate(frost,10,2.12);
        check(resume.Policy.Clock(At(60),2.5)&&!resume.Policy.Playing(2.5),"sleep with paused monotonic clock");
        resume.Activate(App(Host.Orbit,11,59),12,60.1);
        check(resume.Starts==1,"process restored while asleep");
        resume.Activate(App(Host.Orbit,12,60.4),12,60.8);
        check(resume.Starts==2,"new process after wake");
        var gap=new Session();gap.Policy.Clock(At(1),1);
        check(gap.Policy.Clock(At(8),8),"suspension seen by both clocks");
        gap.Activate(App(Host.Tide,8,7.1),50,9);
        check(gap.Starts==0,"skip queued foreground after stalled tick");
        gap.Activate(default(AppRun),50,9.3);
        gap.Activate(App(Host.None,65,9.2),11,9.8);
        gap.Activate(App(Host.Frost,34,9.9),0,10);
        check(gap.Starts==0,"unknown process and no foreground fail closed");
        var many=new Session();
        for(int n=1;n<=512;n++){
            AppRun run=App((Host)(n%3),n%9+1,n);
            many.Activate(run,n%7+1,n+.25);
            many.Blur();many.Activate(run,n%7+8,n+.57);
        }
        check(many.Starts==512&&many.Policy.Tracked<=32,"long-running tray bounds state and never replays a recent process");
        Console.WriteLine("Opening policy OK: all three clients, 512 launch/restore pairs");
    }
}
