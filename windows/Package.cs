using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;

namespace Rift {
    internal sealed partial class Package {
        internal static readonly Encoding Utf8=new UTF8Encoding(false,true);
        internal const string TideName="dsh-rift-tide", OrbitName="rift-orbit";
        internal const string Signature="rift-themes/cjy-cwj/v1";
        internal static readonly string[] ArtFiles={"frost.png","glacier.jpg","snowday.jpg","moonrise.jpg","tide.png","reef.jpg","nova.png","orbit.jpg"};
        static readonly string[] StarFiles={"plugin.json","themes/orbit.json","assets/home.svg","assets/chat.svg"};
        static readonly string[] SeaFiles={"package.json","index.js","cordis.patch.yml","client.js"};
        internal readonly string Data, Codex, Profile, Plugins, Source;
        internal string App {get{return Path.Combine(Data,"app");}}
        internal string CodexFile {get{return Path.Combine(Codex,"config.toml");}}
        internal string TideFolder {get{return Path.Combine(Profile,"node_modules",TideName);}}
        internal string StarFolder {get{return Path.Combine(Plugins,OrbitName);}}
        internal string PatchFile {get{return Path.Combine(Profile,"cordis.patch.yml");}}
        internal string State {get{return Path.Combine(Data,"state");}}
        internal readonly List<string> Notes=new List<string>();

        internal Package(string source,string data,string codex,string profile,string plugins) {
            Source=source;Data=data;Codex=codex;Profile=profile;Plugins=plugins;
        }
        internal static Package Local(string source) {
            string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string codex=Environment.GetEnvironmentVariable("CODEX_HOME");
            if(string.IsNullOrEmpty(codex)|| !Path.IsPathRooted(codex))codex=Path.Combine(home,".codex");
            return new Package(source,Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RiftThemes"),
              codex,Path.Combine(home,".dsh","profiles","desktop"),Path.Combine(home,".gemini","config","plugins"));
        }
        internal static string Read(string path) {
            return File.Exists(path)?File.ReadAllText(path,Utf8):"";
        }
        static void NoLink(string path) {
            if((File.Exists(path)||Directory.Exists(path)) && (File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("拒绝写入链接目录或文件 "+Path.GetFileName(path));
        }
        internal static void Write(string path,string value) {Write(path,Utf8.GetBytes(value));}
        internal static void Write(string path,byte[] bytes) {
            string dir=Path.GetDirectoryName(path);NoLink(dir);
            Directory.CreateDirectory(dir);NoLink(path);
            string temp=Path.Combine(dir,".rift-"+Guid.NewGuid().ToString("N")+".tmp");
            try {
                File.WriteAllBytes(temp,bytes);
                if(File.Exists(path)) File.Replace(temp,path,null);
                else File.Move(temp,path);
            } finally {if(File.Exists(temp))File.Delete(temp);}
        }
        static string Eol(string raw){return raw.Contains("\r\n")?"\r\n":"\n";}
        static string Digest(byte[] data) {using(var hash=SHA256.Create())return Convert.ToBase64String(hash.ComputeHash(data));}
        static string Stamp(string path){return Path.Combine(path,".rift-installed");}
        internal static bool Owned(string path){
            return File.Exists(Stamp(path)) && Read(Stamp(path)).StartsWith(Signature+"\n",StringComparison.Ordinal);
        }
        internal static bool Clean(string path) {
            if(!Owned(path))return false;
            var rows=Read(Stamp(path)).Split('\n').Skip(1).Where(l=>l.Length>0);
            foreach(string row in rows) {
                var parts=row.Split('\t');
                if(parts.Length!=2 || parts[0].Contains("..") || parts[0].Contains("\\") || Path.IsPathRooted(parts[0]))return false;
                string file=Path.Combine(path,parts[0]);
                if(!File.Exists(file)||Digest(File.ReadAllBytes(file))!=parts[1])return false;
            }
            return true;
        }
        static void Deploy(string dest,Dictionary<string,byte[]> files) {
            NoLink(dest);
            if(Directory.Exists(dest)&&Directory.EnumerateFileSystemEntries(dest).Any()&&!Clean(dest))
                throw new IOException("目录已存在，含非本包文件或手工改动。保留原目录 "+Path.GetFileName(dest));
            string parent=Path.GetDirectoryName(dest);
            NoLink(parent);Directory.CreateDirectory(parent);
            var manifest=new StringBuilder(Signature+"\n");
            bool same=true;
            foreach(var row in files) {
                string target=Path.Combine(dest,row.Key);
                string hash=Digest(row.Value);
                if(!File.Exists(target)||Digest(File.ReadAllBytes(target))!=hash)same=false;
                manifest.Append(row.Key).Append('\t').Append(hash).Append('\n');
            }
            if(same&&Read(Stamp(dest))==manifest.ToString())return;
            var saved=new Dictionary<string,byte[]>();
            try {
                foreach(var row in files) {
                    string target=Path.Combine(dest,row.Key);NoLink(target);
                    saved[target]=File.Exists(target)?File.ReadAllBytes(target):null;
                    Write(target,row.Value);
                }
                Write(Stamp(dest),manifest.ToString());
            }catch {
                foreach(var pair in saved) {
                    if(pair.Value==null){if(File.Exists(pair.Key))File.Delete(pair.Key);}
                    else Write(pair.Key,pair.Value);
                }
                throw;
            }
        }
        internal static bool Withdraw(string dest,IEnumerable<string> allowed) {
            if(!Directory.Exists(dest))return true;
            NoLink(dest);
            if(!Clean(dest))return false;
            var ours=Read(Stamp(dest)).Split('\n').Skip(1).Where(s=>s.Length>0).Select(s=>s.Split('\t')[0]).ToArray();
            if(ours.Except(allowed).Any())return false;
            foreach(string key in ours){
                string file=Path.Combine(dest,key);
                NoLink(Path.GetDirectoryName(file));NoLink(file);File.Delete(file);
            }
            File.Delete(Stamp(dest));
            foreach(string key in ours.Select(k=>Path.GetDirectoryName(k)).Where(k=>!string.IsNullOrEmpty(k)).Distinct()){
                string dir=Path.Combine(dest,key);
                if(Directory.Exists(dir)&&!Directory.EnumerateFileSystemEntries(dir).Any())Directory.Delete(dir);
            }
            if(!Directory.EnumerateFileSystemEntries(dest).Any())Directory.Delete(dest);
            return true;
        }
        public void ProgramFiles(string runningFile) {
            NoLink(Data);Directory.CreateDirectory(Data);
            var d=new Dictionary<string,byte[]>();
            foreach(string file in ArtFiles)d["media/"+file]=File.ReadAllBytes(Path.Combine(Source,"media",file));
            d["RiftThemes.exe"]=File.ReadAllBytes(runningFile);
            Deploy(App,d);
        }
        public bool RemoveProgram() {
            return Withdraw(App,ArtFiles.Select(s=>"media/"+s).Concat(new[]{"RiftThemes.exe"}));
        }
        static void WriteUnchanged(string file,string expected,string next) {
            if(Read(file)!=expected)throw new IOException("应用正在更新设置，已保留最新版本。请片刻后重装。");
            if(expected!=next)Write(file,next);
        }
        public void Orbit() {
            var items=new Dictionary<string,byte[]>();
            foreach(string file in StarFiles) {
                byte[] data=File.ReadAllBytes(Path.Combine(Source,"antigravity",file));
                if(file.EndsWith(".svg")&&data.Length>524288)throw new IOException("壁纸超过 512 KiB");
                items.Add(file,data);
            }
            NoLink(Plugins);Deploy(StarFolder,items);
        }
        public void RestoreOrbit() {
            if(!Withdraw(StarFolder,StarFiles))Notes.Add("星轨目录有改动，已保留");
        }
        static string Block(string nl) {
            return "# >>> Rift Themes / "+TideName+nl+"- insert:"+nl+"    - id: "+TideName+nl+"      name: "+TideName+nl+"# <<< Rift Themes / "+TideName+nl;
        }
        public string BuildClient(){
            string dir=Path.Combine(Source,"dsh");
            string css=Read(Path.Combine(dir,"tide.css")).Replace("@@REEF@@",Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Source,"media","reef.jpg"))));
            string actor=Read(Path.Combine(dir,"whale.svg")).Replace("@@WHALE@@",Convert.ToBase64String(File.ReadAllBytes(Path.Combine(Source,"media","tide.png"))));
            string c=Read(Path.Combine(dir,"client.template.js"));
            string assets=css+actor;
            if(css.Length<1000||actor.Length<1000||assets.IndexOf((char)96)>=0||assets.Contains("$"+"{"))
                throw new IOException("主题资源格式异常");
            string result=c.Replace("@@CSS@@",css).Replace("@@ACTOR@@",actor);
            if(result.Contains("@@")||result.Length<2000)throw new IOException("客户端资源不完整");
            return result;
        }
        public void Tide() {
            if(!File.Exists(Path.Combine(Profile,"package.json")))throw new IOException("请先打开一次 DeepSeek Harness 建立 desktop 配置");
            NoLink(Profile);
            string raw=Read(PatchFile), nl=Eol(raw), block=Block(nl);
            string state=Path.Combine(State,"dsh.txt");
            bool same=raw.Contains(block)&&Owned(TideFolder);
            if(!same&&raw.Contains(TideName))throw new IOException("已有同名 DSH 条目，未覆盖");
            if(!same&&raw.Trim().Length>0&&raw.Trim()!="[]"&&!Regex.IsMatch(raw,@"(?m)^- "))throw new IOException("DSH 不是常规列表格式，未覆盖");
            var files=new Dictionary<string,byte[]>();
            foreach(var file in SeaFiles)files[file]=file=="client.js"?Utf8.GetBytes(BuildClient()):File.ReadAllBytes(Path.Combine(Source,"dsh",file));
            Deploy(TideFolder,files);
            if(same)return;
            bool empty=raw.Trim()=="[]";
            bool join=raw.Length>0&&!raw.EndsWith("\n")&&!empty;
            string final=empty?block:raw+(join?nl:"")+block;
            try {
                Write(state,(File.Exists(PatchFile)?"1":"0")+(join?"1":"0")+(empty?raw:""));
                WriteUnchanged(PatchFile,raw,final);
            }catch {
                Withdraw(TideFolder,SeaFiles);if(File.Exists(state))File.Delete(state);throw;
            }
        }
        public void RestoreTide() {
            if(!Owned(TideFolder)&&!File.Exists(Path.Combine(State,"dsh.txt")))return;
            string state=Path.Combine(State,"dsh.txt"),meta=Read(state);
            string raw=Read(PatchFile),nl=Eol(raw);
            string block=Block(nl);
            if(raw.Contains(block)) {
                string next=raw.Replace(block,"");
                if(meta.Length>=2) {
                    if(meta[1]=='1'&&raw.EndsWith(block)&&next.EndsWith(nl))next=next.Substring(0,next.Length-nl.Length);
                    if(meta.Length>2&&next.Length==0)next=meta.Substring(2);
                }
                if(meta.StartsWith("0")&&next==""&&raw==Read(PatchFile))File.Delete(PatchFile);
                else WriteUnchanged(PatchFile,raw,next);
            } else if(raw.Contains(TideName)) {
                Notes.Add("DSH 启用项已被修改，保留插件与配置。");return;
            }
            if(!Withdraw(TideFolder,SeaFiles))Notes.Add("DSH 插件目录有改动，已保留。");
            if(File.Exists(state))File.Delete(state);
        }
    }
}
