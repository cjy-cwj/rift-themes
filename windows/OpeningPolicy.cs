using System;
using System.Collections.Generic;

namespace Rift {
    // One decision per application process. The window is only the current
    // destination; minimising it or rebuilding Chromium's UI cannot rearm it.
    internal enum OpeningPhase { Quiet, Waiting, Ready, Playing }
    internal sealed class OpeningPolicy {
        internal const int SignInSeconds=12, FirstFocusSeconds=15;
        internal const double SettleSeconds=.085;
        const long MaxAge=FirstFocusSeconds*TimeSpan.TicksPerSecond;
        readonly HashSet<AppRun> claimed=new HashSet<AppRun>();
        readonly long trayStart;
        long acceptAfter,previousUtc;
        double previousTick,waitingAt;
        IntPtr target;
        AppRun owner;

        internal OpeningPhase Phase {get;private set;}
        internal double StartedAt {get;private set;}
        internal string Decision {get;private set;}
        internal int Tracked {get{return claimed.Count;}}
        internal OpeningPolicy(long startUtc,bool signIn) {
            trayStart=startUtc;
            acceptAfter=startUtc+(signIn?SignInSeconds*TimeSpan.TicksPerSecond:0);
            Decision="idle";
        }
        // Detect suspend or a long dispatcher pause even on systems where the
        // monotonic timer stops in sleep. Never deliver a stale launch on wake.
        internal bool Clock(long utc,double now) {
            bool pause=previousUtc!=0&&(now-previousTick>4 || utc-previousUtc>4*TimeSpan.TicksPerSecond ||
                                         utc<previousUtc-TimeSpan.TicksPerSecond);
            if(pause) {
                Leave();
                acceptAfter=utc<previousUtc?utc:Math.Max(acceptAfter,utc);
            }
            previousUtc=utc;previousTick=now;
            return pause;
        }
        internal void Leave() {
            target=IntPtr.Zero;owner=default(AppRun);Phase=OpeningPhase.Quiet;
        }
        internal bool Matches(AppRun app,IntPtr h) {
            return target!=IntPtr.Zero&&target==h&&owner.Equals(app);
        }
        internal OpeningPhase Observe(AppRun app,IntPtr h,bool enabled,long utc,double now) {
            if(!app.Valid||h==IntPtr.Zero) {
                Leave();Decision="unavailable";return Phase;
            }
            if(!Matches(app,h)) {
                owner=app;target=h;Phase=OpeningPhase.Quiet;
                if(app.BornUtc<=acceptAfter) {
                    Decision=app.BornUtc<=trayStart?"existing":"signin-or-resume";
                    return Phase;
                }
                if(app.BornUtc>utc||utc-app.BornUtc>MaxAge) {Decision="late-focus";return Phase;}
                // Expire entries only after the new-process window is over. Neither
                // visibility nor transient foreground loss affects this set.
                if(claimed.Count>=32) {
                    long expiry=utc-MaxAge;
                    claimed.RemoveWhere(r=>r.BornUtc<expiry);
                }
                if(!claimed.Add(app)){Decision="already-seen";return Phase;}
                // Claim before loading art and even when motion is disabled. Cancelling
                // a pending or playing intro must never cause a delayed start.
                Phase=OpeningPhase.Waiting;waitingAt=now;Decision="candidate";
            }
            if(!enabled) {
                if(Phase!=OpeningPhase.Quiet)Decision="disabled";
                Phase=OpeningPhase.Quiet;
            } else if(Phase==OpeningPhase.Waiting) {
                if(now-waitingAt>1.2){Phase=OpeningPhase.Quiet;Decision="expired";}
                else if(now-waitingAt>=SettleSeconds)Phase=OpeningPhase.Ready;
            } else if(Phase==OpeningPhase.Playing&&now-StartedAt>=Cinema.Duration) {
                Phase=OpeningPhase.Quiet;
            }
            return Phase;
        }
        internal bool Start(double now) {
            if(Phase!=OpeningPhase.Ready)return false;
            if(now-waitingAt>1.2){Phase=OpeningPhase.Quiet;Decision="expired";return false;}
            StartedAt=now;Phase=OpeningPhase.Playing;
            return true;
        }
        internal bool Playing(double now) {
            return Phase==OpeningPhase.Playing&&now-StartedAt<Cinema.Duration;
        }
    }
}
