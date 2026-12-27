using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Rift {
    // Codex normalizes inline TOML themes to separate tables on exit. Restrict the
    // editable grammar to its flat colour, font, and semantic tables. Unknown shapes
    // are left alone; the remainder of config.toml is never serialized by this tool.
    internal sealed class ChromeTables {
        const string Tag="@tables/";
        static readonly Regex Section=new Regex(@"(?m)^[ \t]*\[[ \t]*desktop\.appearanceDarkChromeTheme(?:\.(?<group>fonts|semanticColors))?[ \t]*\][ \t]*(?:#[^\r\n]*)?\r?\n?(?:(?!^[ \t]*\[)[^\n]*\n)*(?:(?!^[ \t]*\[)[^\n]+\z)?");
        static readonly Regex Any=new Regex(@"(?m)^[ \t]*\[[ \t]*desktop\.appearanceDarkChromeTheme\b");
        static readonly Regex Row=new Regex(@"^[ \t]*(?<k>\w+)[ \t]*=[ \t]*(?<v>""(?:[^""\\]|\\.)*""|'[^']*'|\d+|true|false)[ \t]*(?:#.*)?$");
        static readonly string[] Allowed={"accent","accentSource","contrast","ink","opaqueWindows","surface",
            "fonts.ui","fonts.code","semanticColors.diffAdded","semanticColors.diffRemoved","semanticColors.skill"};
        readonly Dictionary<string,string> values=new Dictionary<string,string>();
        readonly List<string> tables=new List<string>();
        internal readonly string Rest;
        internal static ChromeTables Parse(string raw) {
            return Any.IsMatch(raw)?new ChromeTables(raw):null;
        }
        ChromeTables(string raw){
            var groups=new HashSet<string>();
            Rest=Section.Replace(raw,m=>{
                string group=m.Groups["group"].Value;
                if(!groups.Add(group))throw new IOException("深色主题表重复，已保留。");
                foreach(string line in m.Value.Split('\n').Skip(1)){
                    string s=line.Trim();
                    if(s.Length==0||s.StartsWith("#"))continue;
                    Match row=Row.Match(s);
                    string k=(group==""?"":group+".")+row.Groups["k"].Value;
                    if(!row.Success||!Allowed.Contains(k)||values.ContainsKey(k))
                        throw new IOException("深色主题有额外字段，已保留。");
                    values[k]=row.Groups["v"].Value;
                }
                tables.Add(m.Value);
                return "";
            });
            if(Any.IsMatch(Rest)||groups.Count==0)throw new IOException("未识别的深色主题格式，已保留。");
        }
        string Value(string key){return values.ContainsKey(key)?values[key]:"\"\"";}
        internal string Fonts {get{return "fonts = { code = "+Value("fonts.code")+", ui = "+Value("fonts.ui")+" }";}}
        internal string Save(){return Tag+Convert.ToBase64String(Package.Utf8.GetBytes(string.Concat(tables)));}
        internal static bool IsSaved(string row){return row.StartsWith(Tag,StringComparison.Ordinal);}
        internal static string ReadSaved(string row){
            if(!IsSaved(row))return "";
            string data=Package.Utf8.GetString(Convert.FromBase64String(row.Substring(Tag.Length)));
            var test=Parse(data);
            if(test==null||test.Rest.Length!=0)throw new IOException("外观备份无效。");
            return data;
        }
        internal bool Matches(string installed) {
            // 1.0 originally requested 57; the desktop app quantizes that to 60.
            if(values.Count!=Allowed.Length)return false;
            foreach(var pair in values){
                string name=pair.Key.Split('.').Last();
                string value=pair.Value;
                string pattern=@"(?:^|[\s,{])"+name+@"\s*=\s*"+Regex.Escape(value)+@"(?=$|[\s,}])";
                if(!Regex.IsMatch(installed,pattern)&&!(name=="contrast"&&value=="60"&&installed.Contains("contrast = 57,")))return false;
            }
            return true;
        }
    }
}
