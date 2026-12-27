using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Diagnostics;
using System.Windows;
using System.Runtime.InteropServices;
using System.Windows.Threading;

[assembly: AssemblyTitle("Rift Themes")]
[assembly: AssemblyCompany("cjy-cwj")]
[assembly: AssemblyProduct("Rift Themes")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]

namespace Rift {
    internal static class Setup {
        static readonly string Running=Assembly.GetExecutingAssembly().Location;
        static readonly Package Pack=Package.Local(Path.GetDirectoryName(Path.GetDirectoryName(Running)));
        static string AppPath {get{return Path.Combine(Pack.App,"RiftThemes.exe");}}
        static string LinkPath(Environment.SpecialFolder f) {
            return Path.Combine(Environment.GetFolderPath(f),"Rift Themes.lnk");
        }
        static void Link(Environment.SpecialFolder f,bool on,string args) {
            string path=LinkPath(f);
            if(!on&&!File.Exists(path))return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
            dynamic link=shell.CreateShortcut(path);
            try {
                if(File.Exists(path)&&!String.Equals((string)link.TargetPath,AppPath,StringComparison.OrdinalIgnoreCase))
                    throw new IOException("保留了自定义同名快捷方式。");
                if(on){
                    link.TargetPath=AppPath;link.WorkingDirectory=Pack.App;link.Arguments=args;
                    link.Description="Rift Themes · 霜隙 / 潮汐 / 星轨";
                    link.IconLocation=AppPath+",0";link.Save();
                }else File.Delete(path);
            }finally {
                Marshal.FinalReleaseComObject(link);
                Marshal.FinalReleaseComObject(shell);
            }
        }
        internal static bool AutoStarts(){return File.Exists(LinkPath(Environment.SpecialFolder.Startup));}
        internal static void SetAuto(bool enabled){ Link(Environment.SpecialFolder.Startup,enabled,"--tray"); }
        static bool Try(string label,Action work) {
            try{work();Console.WriteLine(label+" OK");return true;}
            catch(Exception ex){Pack.Notes.Add(label+" · "+ex.Message);return false;}
        }
        static bool TargetAvailable(int n) {
            if(n==0)return File.Exists(Pack.CodexFile);
            if(n==1)return File.Exists(Path.Combine(Pack.Profile,"package.json"));
            return Directory.Exists(Path.GetDirectoryName(Pack.Plugins));
        }
        internal static int Install(string[] args) {
            string prev=Package.Read(Path.Combine(Pack.Data,"live.txt"));
            bool first=!Package.Owned(Pack.App);
            if(!File.Exists(Path.Combine(Pack.Source,"media","frost.png")))throw new IOException("请完整解压主题包，保留 media 文件夹。");
            Program.Stop();
            Pack.ProgramFiles(Running);
            bool explicitChoice=args.Any(x=>x=="--codex"||x=="--dsh"||x=="--antigravity");
            var actions=new Action[]{Pack.Frost,Pack.Tide,Pack.Orbit};
            var names=new[]{"Codex","DeepSeek Harness","Antigravity"};
            var switches=new[]{"--codex","--dsh","--antigravity"};
            var flags=prev.Length==3?prev.ToCharArray():"000".ToCharArray();
            for(int n=0;n<3;n++) {
                if(explicitChoice?!args.Contains(switches[n]):!TargetAvailable(n))continue;
                if(Try(names[n],actions[n]))flags[n]='1';
            }
            Package.Write(Path.Combine(Pack.Data,"live.txt"),new string(flags));
            Try("开始菜单",delegate{Link(Environment.SpecialFolder.Programs,true,"--preview");});
            if(args.Contains("--no-startup"))Try("已停用开机启动",delegate{SetAuto(false);});
            else if(first||args.Contains("--startup"))Try("登录启动",delegate{SetAuto(true);});
            if(!args.Contains("--no-run")) {
                var spec=new ProcessStartInfo(AppPath,args.Contains("--quiet")?"--tray":"--preview");
                spec.WorkingDirectory=Pack.App;
                Process.Start(spec);
            }
            return Result(args,"已安装主题。重开 Codex 和 DSH 后会读取新配色。在 Antigravity 的外观设置选择「Rift · 星轨」。");
        }
        internal static int Uninstall(string[] args) {
            Program.Stop();
            Try("Codex",Pack.RestoreFrost);
            Try("DSH",Pack.RestoreTide);
            if(Package.Owned(Pack.StarFolder))Try("Antigravity",Pack.RestoreOrbit);
            Try("开机启动",delegate{SetAuto(false);});
            Try("开始菜单",delegate{Link(Environment.SpecialFolder.Programs,false,"");});
            if(Package.Owned(Pack.App)) {
                Try("Windows 动效",delegate{if(!Pack.RemoveProgram())throw new IOException("已保留修改过的本地程序文件");});
                foreach(string file in new[]{"motion.txt","live.txt","opening.log"}) {
                    string path=Path.Combine(Pack.Data,file);if(File.Exists(path))File.Delete(path);
                }
            }
            foreach(string dir in new[]{Pack.State,Pack.Data})if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
            return Result(args,"主题已移除。重新打开应用会加载之前的配置。");
        }
        static int Result(string[] args,string done){
            foreach(var line in Pack.Notes)Console.Error.WriteLine(line);
            if(!args.Contains("--quiet")&&(args.Contains("--uninstall")||Pack.Notes.Count>0))
                MessageBox.Show(Pack.Notes.Count==0?done:string.Join("\n",Pack.Notes),"Rift Themes");
            return Pack.Notes.Count==0?0:2;
        }
    }

    internal static class Program {
        const string Instance=@"Local\RiftThemes-cjy-cwj-Desktop-v1";
        static bool Signal(string name) {
            EventWaitHandle ev;
            if(!EventWaitHandle.TryOpenExisting(Instance+name,out ev))return false;
            using(ev){return ev.Set();}
        }
        internal static void Stop() {
            if(!Signal(".Stop"))return;
            for(int i=0;i<70;i++) {
                Mutex pending;
                if(!Mutex.TryOpenExisting(Instance,out pending)){Thread.Sleep(160);return;}
                pending.Dispose();Thread.Sleep(100);
            }
            throw new InvalidOperationException("请先在托盘退出 Rift Themes，当前文件未被替换。");
        }
        [STAThread] static int Main(string[] args) {
            try {
                if(args.Contains("--install"))return Setup.Install(args);
                if(args.Contains("--uninstall"))return Setup.Uninstall(args);
                if(args.Contains("--stop")){Stop();return 0;}
                bool first;
                using(var guard=new Mutex(true,Instance,out first)){
                    if(!first){if(!args.Contains("--tray"))Signal(".Preview");return 0;}
                    using(var stop=new EventWaitHandle(false,EventResetMode.AutoReset,Instance+".Stop"))
                    using(var show=new EventWaitHandle(false,EventResetMode.AutoReset,Instance+".Preview")){
                        var app=new Application {ShutdownMode=ShutdownMode.OnExplicitShutdown};
                        using(var companion=new Companion(!args.Contains("--tray"),args.Contains("--diagnostics"))) {
                            var events=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(230)};
                            events.Tick+=delegate {
                                if(stop.WaitOne(0)){events.Stop();companion.Closing=true;app.Shutdown();return;}
                                if(show.WaitOne(0))companion.Preview(Host.Frost,true);
                            };
                            app.Exit+=delegate{events.Stop();companion.Dispose();};
                            events.Start();
                            int status=app.Run();
                            guard.ReleaseMutex();return status;
                        }
                    }
                }
            }catch(Exception ex){
                Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message);
                if(!args.Contains("--quiet")&&!args.Contains("--tray"))MessageBox.Show(ex.Message,"Rift Themes");
                return 1;
            }
        }
    }
}
