using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Xml;
using Rift;

class PackageTests {
    static int count;
    static void Check(bool ok,string label){if(!ok)throw new Exception("FAIL "+label);count++;}
    [STAThread] static int Main(string[] args){
        try{Run(args);return 0;}
        catch(Exception ex){
            Console.Error.WriteLine(ex.GetType().FullName+" "+ex.Message);
            Console.Error.WriteLine(ex.StackTrace);
            return 1;
        }
    }
    static void Run(string[] args){
        string source=Path.GetFullPath(args[0]);
        string dir=Path.GetFullPath(args[1]);
        if(Directory.Exists(dir))throw new Exception("Use a new scratch directory");
        Directory.CreateDirectory(dir);
        var kit=new Package(source,Path.Combine(dir,"data"),Path.Combine(dir,"codex"),Path.Combine(dir,"desktop"),Path.Combine(dir,"plugins"));
        foreach(string example in new string[]{
            "", "[desktop]", "agent = 'one'\n", "mode=\"x\"",
            "[desktop]\r\nfollowUpQueueMode = \"queue\"\r\n[windows]\r\nitem = 1\r\n",
            "[desktop] # settings\nappearanceTheme = \"light\"\nother = false\n[section]\nkey = true\n",
            "[desktop]\nappearanceLightChromeTheme = { fonts = { ui = \"Inter\", code = \"Fira Code\" }, opaqueWindows = false }\nappearanceTheme=\"system\"\n[[other]]\npath='repo'\n",
            "[desktop]\nappearanceTheme=\"system\""
        }) {
            Package.Write(kit.CodexFile,example);
            kit.Frost();string first=Package.Read(kit.CodexFile);
            Check(first.Contains("appearanceTheme = \"light\"")&&first.Contains("#F3FAFF"),"colour");
            if(example.Contains("Inter"))Check(first.Contains("Inter"),"font preservation");
            kit.Frost();Check(first==Package.Read(kit.CodexFile),"Codex reinstall");
            kit.RestoreFrost();Check(Package.Read(kit.CodexFile)==example,"Codex round trip");
        }
        const string tables="[desktop.appearanceLightChromeTheme ]\naccent = \"#1476CE\"\naccentSource = \"custom\"\ncontrast = 45\nink = \"#142F50\"\nopaqueWindows = true\nsurface = \"#F3FAFF\"\n\n[desktop.appearanceLightChromeTheme.fonts]\ncode = \"\"\nui = \"\"\n\n[desktop.appearanceLightChromeTheme.semanticColors]\ndiffAdded = \"#067965\"\ndiffRemoved = \"#BD3959\"\nskill = \"#5157B8\"\n";
        const string tail="[projects.example]\nkey = 17\n";
        string custom=tables.Replace("#F3FAFF","#112233").Replace("contrast = 45","contrast = 40");
        foreach(string initial in new[]{"[desktop]\n", "[desktop]\nappearanceTheme = \"light\"\n"+custom, "[desktop]\nappearanceLightChromeTheme = { opaqueWindows = false }\n"}){
            foreach(string eol in new[]{"\n","\r\n"}){
                string start=(initial+tail).Replace("\n",eol);
                Package.Write(kit.CodexFile,start);kit.Frost();
                string active=Package.Read(kit.CodexFile);kit.Frost();
                Check(Package.Read(kit.CodexFile)==active,"inline repeat");
                string canonical=("[desktop]\nappearanceTheme = \"light\"\n"+tables+tail).Replace("\n",eol);
                Package.Write(kit.CodexFile,canonical);
                kit.Frost();
                Check(Package.Read(kit.CodexFile)==canonical,"app canonicalization");
                kit.RestoreFrost();
                Check(Package.Read(kit.CodexFile)==start,"restore after app canonicalization");
            }
        }
        Package.Write(kit.CodexFile,"[desktop]\n");kit.Frost();
        string migrated=Path.Combine(kit.State,"codex-light.txt");
        string current=Package.Read(migrated);
        Package.Write(migrated,current.Replace("contrast = 45","contrast = 60"));
        Package.Write(kit.CodexFile,Package.Read(kit.CodexFile).Replace("contrast = 45","contrast = 60"));
        kit.Frost();
        Check(Package.Read(migrated)==current&&Package.Read(kit.CodexFile).Contains("contrast = 45"),"migrate inline light contrast");
        Package.Write(migrated,current.Replace("contrast = 45","contrast = 60"));
        Package.Write(kit.CodexFile,"[desktop]\nappearanceTheme = \"light\"\n"+tables);
        kit.Frost();kit.RestoreFrost();
        Check(Package.Read(kit.CodexFile)=="[desktop]\n","restore normalized light contrast");
        Package.Write(kit.CodexFile,"[desktop]\n");kit.Frost();
        Package.Write(kit.CodexFile,"[desktop]\nappearanceTheme = \"light\"\n"+custom);
        kit.RestoreFrost();
        Check(Package.Read(kit.CodexFile)=="[desktop]\n"+custom,"keep later table edits");
        Package.Write(kit.CodexFile,"[desktop]\nmode=\"x\"\n");
        kit.Frost();
        Package.Write(kit.CodexFile,Package.Read(kit.CodexFile).Replace("\"light\"","\"dark\"")+"\n[more]\na=2\n");
        kit.RestoreFrost();
        Check(Package.Read(kit.CodexFile).Contains("\"dark\"")&&Package.Read(kit.CodexFile).Contains("a=2"),"later edits");
        string oldState=Path.Combine(kit.State,"codex.txt");
        string legacy=tables.Replace("appearanceLightChromeTheme","appearanceDarkChromeTheme").Replace("contrast = 45","contrast = 60")
            .Replace("#1476CE","#78DFFF").Replace("#142F50","#E5F4FF").Replace("#F3FAFF","#081326")
            .Replace("#067965","#64E7C4").Replace("#BD3959","#FF8BAA").Replace("#5157B8","#AEADFF");
        string oldLine="appearanceDarkChromeTheme = { accent = \"#78DFFF\", accentSource = \"custom\", contrast = 57, fonts = { code = \"\", ui = \"\" }, ink = \"#E5F4FF\", opaqueWindows = true, semanticColors = { diffAdded = \"#64E7C4\", diffRemoved = \"#FF8BAA\", skill = \"#AEADFF\" }, surface = \"#081326\" }";
        string oldData="0110\n\n\nappearanceTheme = \"dark\"\n"+oldLine;
        foreach(bool change in new[]{false,true}){
            Package.Write(oldState,oldData);
            Package.Write(kit.CodexFile,"[desktop]\nappearanceTheme = \"dark\"\n"+legacy+tail);
            kit.Frost();kit.Frost();
            string next=Package.Read(kit.CodexFile);
            Check(next.Contains("#F3FAFF")&&next.Contains(legacy)&&next.Contains(tail)&&Package.Read(oldState)==oldData,"preserve 1.0 backup during upgrade");
            Package.Write(kit.CodexFile,"[desktop]\nappearanceTheme = \""+(change?"dark":"light")+"\"\n"+legacy+tables+tail);
            kit.RestoreFrost();
            Check(Package.Read(kit.CodexFile)=="[desktop]\n"+(change?"appearanceTheme = \"dark\"\n":"")+tail,"1.0 normalized downgrade, manual change="+change);
        }
        Package.Write(Path.Combine(kit.Profile,"package.json"),"{}");
        foreach(string example in new string[]{"", "[]\n", "- id: demo", "- id: sample\r\n  name: demo\r\n"}) {
            Package.Write(kit.PatchFile,example);kit.Tide();kit.Tide();
            Check(Package.Clean(kit.TideFolder),"Tide manifest");
            Check(Package.Read(kit.PatchFile).Split(new[]{"- id: dsh-rift-tide"},StringSplitOptions.None).Length==2,"Tide single");
            kit.RestoreTide();Check(Package.Read(kit.PatchFile)==example,"Tide restore");
        }
        Package.Write(kit.PatchFile,"- id: ok\n");
        kit.Tide();File.AppendAllText(kit.PatchFile,"- id: newer\n");kit.RestoreTide();
        Check(Package.Read(kit.PatchFile)=="- id: ok\n- id: newer\n","Tide concurrent changes");
        kit.Orbit();kit.Orbit();
        Check(Package.Clean(kit.StarFolder),"Orbit");
        foreach(string f in new[]{"home","chat"}){
            var svg=new XmlDocument();svg.XmlResolver=null;
            svg.Load(Path.Combine(kit.StarFolder,"assets",f+".svg"));
            Check(svg.DocumentElement.LocalName=="svg","svg");
        }
        Package.Write(Path.Combine(kit.StarFolder,"keep.txt"),"test");
        kit.RestoreOrbit();Check(File.Exists(Path.Combine(kit.StarFolder,"keep.txt")),"preserve other files");
        bool blocked=false;
        try{kit.Orbit();}catch(IOException){blocked=true;}
        Check(blocked,"conflicting directory");
        Package.Write(Path.Combine(dir,"client.js"),kit.BuildClient());
        var layout=new HomeLayout(IntPtr.Zero,new Rect(0,0,2560,1528),1.5);
        layout.Consider(new Rect(942,1379,1068,60));layout.Place();Check(!layout.Home,"existing thread");
        foreach(double dpi in new double[]{1,1.25,1.5,2}){
            var l=new HomeLayout(IntPtr.Zero,new Rect(-1010,30,1420*dpi,900*dpi),dpi);
            l.Consider(new Rect(-1010+460*dpi,30+412*dpi,724*dpi,43*dpi));l.Place();
            Check(l.Home&&l.Band.Top>=48*dpi&&l.Band.Bottom<l.Editor.Top-65*dpi,"home at scale "+dpi);
        }
        OpeningTests.Run(Check);
        Frames.Run(source,Check);
        StudioTests.Run(source,dir,Check);
        Console.WriteLine("Passed "+count+" package, layout and rendering assertions");
    }
}
