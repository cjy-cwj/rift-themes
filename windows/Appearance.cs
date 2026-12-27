using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace Rift {
    internal sealed partial class Package {
        static readonly string[] Fields={"appearanceTheme","appearanceLightChromeTheme"};
        static Match Desktop(string raw) {
            return Regex.Match(raw,@"(?m)^[ \t]*\[[ \t]*desktop[ \t]*\][ \t]*(?:#[^\r\n]*)?\r?$");
        }
        static string Body(string raw,out int offset,out int end){
            Match m=Desktop(raw);
            if(!m.Success)throw new IOException("未找到 [desktop] 配置段");
            offset=m.Index+m.Length;
            if(offset<raw.Length&&raw[offset]=='\n')offset++;
            Match next=Regex.Match(raw.Substring(offset),@"(?m)^[ \t]*\[{1,2}[ \t]*[a-zA-Z_'""0-9-]");
            end=next.Success?offset+next.Index:raw.Length;
            return raw.Substring(offset,end-offset);
        }
        static Regex Field(string key){return new Regex(@"(?m)^[ \t]*"+Regex.Escape(key)+@"[ \t]*=[^\r\n]*\r?$");}
        static string ValueLine(string row){return row.TrimEnd('\r','\n');}
        // Save only the replaced appearance keys; never duplicate credentials or another profile.
        public void Frost() {
            NoLink(Codex);
            string original=Read(CodexFile),s=original,nl=Eol(s);
            var expanded=ChromeTables.Parse(s,true);
            if(expanded!=null)s=expanded.Rest;
            bool created=!Desktop(s).Success;
            if(created) {
                if(s.Length>0&&!s.EndsWith("\n"))s+=nl;
                s+="[desktop]"+nl;
            }
            if(Regex.IsMatch(s,@"(?m)^\s*\[desktop\.appearance(LightChromeTheme|Theme)\b"))
                throw new IOException("外观使用多行 TOML 表，保留原表。");
            int a,b;
            string section=Body(s,out a,out b);
            var previous=new string[2];
            for(int i=0;i<2;i++) {
                var all=Field(Fields[i]).Matches(section);
                if(all.Count>1)throw new IOException("外观配置重复，未修改");
                previous[i]=all.Count==0?"":ValueLine(all[0].Value);
            }
            string fonts="fonts = { code = \"\", ui = \"\" }";
            if(expanded!=null) {
                if(previous[1].Length>0)throw new IOException("发现两组浅色外观，未覆盖。");
                fonts=expanded.Fonts;
            }else if(previous[1].Length>0){
                if(!Regex.IsMatch(previous[1],@"=\s*\{.*\}\s*(#.*)?$"))throw new IOException("无法安全合并已有浅色主题");
                var font=Regex.Match(previous[1],@"\bfonts\s*=\s*\{(?:[^{}]|\{[^{}]*\})*\}");
                if(font.Success)fonts=font.Value;
            }
            string[] active={
                "appearanceTheme = \"light\"",
                "appearanceLightChromeTheme = { accent = \"#1476CE\", accentSource = \"custom\", contrast = 45, "+fonts+
                ", ink = \"#142F50\", opaqueWindows = true, semanticColors = { diffAdded = \"#067965\", diffRemoved = \"#BD3959\", skill = \"#5157B8\" }, surface = \"#F3FAFF\" }"
            };
            // The 1.0 dark palette has its own restore record. Leave it and its
            // fonts intact when selecting the new snow-white light palette.
            string state=Path.Combine(State,"codex-light.txt");
            if(File.Exists(state)) {
                string data=Read(state);
                var stored=data.Split('\n');
                if(stored.Length!=5||previous[0]!=stored[3]||
                    !(expanded!=null?expanded.Matches(stored[4]):previous[1]==stored[4]||previous[1]==active[1]))
                    throw new IOException("安装后外观已手动变动，保留当前设置。");
                // Normalize the previous light preset only when our exact inline
                // colour row is still present. Never rewrite a user's other settings.
                if(expanded==null&&stored[4]==active[1].Replace("contrast = 45,","contrast = 60,")){
                    string normalized=Field(Fields[1]).Replace(section,m=>active[1]+(m.Value.EndsWith("\r")?"\r":""));
                    stored[4]=active[1];
                    WriteUnchanged(state,data,string.Join("\n",stored));
                    try {WriteUnchanged(CodexFile,original,s.Substring(0,a)+normalized+s.Substring(b));}
                    catch {Write(state,data);throw;}
                }
                return;
            }
            string prefix="";
            for(int i=0;i<2;i++) {
                if(previous[i].Length==0)prefix+=active[i]+nl;
                else {
                    int slot=i;
                    section=Field(Fields[i]).Replace(section,m=>active[slot]+(m.Value.EndsWith("\r")?"\r":""));
                }
            }
            bool join=a>0&&s[a-1]!='\n';
            if(join)prefix=nl+prefix;
            string next=s.Substring(0,a)+prefix+section+s.Substring(b);
            string meta=(created?"1":"0")+(original.EndsWith("\n")?"1":"0")+(File.Exists(CodexFile)?"1":"0")+(join?"1":"0");
            Write(state,string.Join("\n",new []{meta,previous[0],expanded==null?previous[1]:expanded.Save(),active[0],active[1]}));
            try{WriteUnchanged(CodexFile,original,next);}
            catch{File.Delete(state);throw;}
        }
        public void RestoreFrost() {
            bool keepMode=RestorePalette(true,false);
            RestorePalette(false,keepMode);
        }
        bool RestorePalette(bool light,bool keepMode) {
            string[] fields=light?Fields:new[]{"appearanceTheme","appearanceDarkChromeTheme"};
            string state=Path.Combine(State,light?"codex-light.txt":"codex.txt");
            if(!File.Exists(state))return false;
            var rows=Read(state).Split('\n');
            if(rows.Length!=5 || rows[0].Length!=4)throw new IOException("本地外观备份格式无效");
            if(!File.Exists(CodexFile)){Notes.Add("Codex 原配置已移除，未重建。");return true;}
            string original=Read(CodexFile),raw=original,nl=Eol(raw);
            var expanded=ChromeTables.Parse(raw,light);
            bool owns=expanded!=null&&expanded.Matches(rows[4]);
            if(owns)raw=expanded.Rest;
            bool tables=ChromeTables.IsSaved(rows[2]), restoreTables=false;
            int a,b;
            string section=Body(raw,out a,out b);
            if(owns){
                if(Field(fields[1]).IsMatch(section))throw new IOException("发现两组外观，未覆盖。");
                if(tables)restoreTables=true;
                else if(rows[2].Length>0)section=rows[2]+nl+section;
            }else if(expanded!=null)Notes.Add("已保留手动修改的主题。");
            for(int i=0;i<2;i++){
                if(i==0&&keepMode)continue;
                if(i==1&&expanded!=null)continue;
                var find=Field(fields[i]);var m=find.Match(section);
                if(!m.Success)continue;
                if(ValueLine(m.Value)!=rows[3+i]){
                    if(i==0)keepMode=true;
                    Notes.Add("已保留安装后改动的 "+fields[i]);continue;
                }
                if(i==1&&tables)restoreTables=true;
                if(rows[1+i].Length>0&&!(i==1&&tables))section=section.Remove(m.Index,rows[3+i].Length).Insert(m.Index,rows[1+i]);
                else {
                    int len=m.Length;
                    if(m.Index+len<section.Length&&section[m.Index+len]=='\n')len++;
                    section=section.Remove(m.Index,len);
                }
            }
            string result=raw.Substring(0,a)+section+raw.Substring(b);
            if(rows[0][0]=='1'&&section.Length==0){
                result=raw.Substring(0,Desktop(raw).Index)+raw.Substring(b);
                if(rows[0][1]=='0'&&result.EndsWith(nl))result=result.Substring(0,result.Length-nl.Length);
            }else if(rows[0][3]=='1'&&section.Length==0&&b==raw.Length&&result.EndsWith(nl)){
                result=result.Substring(0,result.Length-nl.Length);
            }
            if(restoreTables) {
                string old=ChromeTables.ReadSaved(rows[2],light);
                int at=Desktop(result).Success?0:result.Length;
                if(Desktop(result).Success){int start;Body(result,out start,out at);}
                string before=result.Substring(0,at);
                if(before.Length>0&&!before.EndsWith("\n"))before+=nl;
                if(at<result.Length&&!old.EndsWith("\n"))old+=nl;
                result=before+old+result.Substring(at);
            }
            if(result==""&&rows[0][2]=='0'&&Read(CodexFile)==original)File.Delete(CodexFile);
            else WriteUnchanged(CodexFile,original,result);
            File.Delete(state);
            return keepMode;
        }
    }
}
