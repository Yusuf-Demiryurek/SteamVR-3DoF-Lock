using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace SteamVrLock {
    static class Steam {
        public static string PathsFile {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"openvr","openvrpaths.vrpath");}}
        public static bool Running() {
            foreach(string name in new[]{"vrserver","vrmonitor","vrcompositor"}) {
                Process[] ps=Process.GetProcessesByName(name);
                bool present=ps.Length>0;
                foreach(Process p in ps)p.Dispose();
                if(present)return true;
            }
            return false;
        }
        public static string[] Paths(string key) {
            try {
                var j=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(PathsFile));
                object value;
                if(j.TryGetValue(key,out value)) {
                    var items=value as System.Collections.IEnumerable;
                    if(items!=null && !(value is string)) {
                        var r=new List<string>();
                        foreach(object o in items)if(o is string)r.Add((string)o);
                        return r.ToArray();
                    }
                }
            } catch {}
            return new string[0];
        }
        public static string FindTool() {
            var roots=new List<string>(Paths("runtime"));
            try {
                using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam")) {
                    string steam=k==null?null:k.GetValue("SteamPath") as string;
                    if(!String.IsNullOrEmpty(steam)){
                        roots.Add(Path.Combine(steam,@"steamapps\common\SteamVR"));
                        string vdf=Path.Combine(steam,@"steamapps\libraryfolders.vdf");
                        if(File.Exists(vdf)){
                            foreach(Match m in Regex.Matches(File.ReadAllText(vdf),"\"path\"\\s+\"([^\"]+)\""))
                                roots.Add(Path.Combine(m.Groups[1].Value.Replace(@"\\",@"\"),@"steamapps\common\SteamVR"));
                        }
                    }
                }
            } catch{}
            foreach(string root in roots) {
                try{
                    string p=Path.Combine(root,@"bin\win64\vrpathreg.exe");
                    if(File.Exists(p))return Path.GetFullPath(p);
                }catch{}
            }
            return null;
        }
        public static bool SamePath(string a,string b) {
            try{return String.Equals(Path.GetFullPath(a).TrimEnd('\\','/'),Path.GetFullPath(b).TrimEnd('\\','/'),StringComparison.OrdinalIgnoreCase);}
            catch{return false;}
        }
        public static string[] Registered() {
            var r=new List<string>();
            foreach(string p in Paths("external_drivers")){
                try {
                    string f=Path.Combine(p,"driver.vrdrivermanifest");
                    if(File.Exists(f)){
                        var manifest=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(File.ReadAllText(f));
                        object name;
                        if(manifest.TryGetValue("name",out name) && String.Equals(name as string,"ds3lock",StringComparison.OrdinalIgnoreCase))r.Add(p);
                    } else if (String.Equals(Path.GetFileName(p.TrimEnd('\\','/')),"ds3lock",StringComparison.OrdinalIgnoreCase))r.Add(p);
                }catch{}
            }
            return r.ToArray();
        }
        public static void RunRegistration(string exe, string verb, string driver) {
            if (verb != "adddriver" && verb != "removedriver")
                throw new ArgumentException("Unexpected registration command.");
            if (!Path.IsPathRooted(driver) || driver.IndexOf('"') >= 0)
                throw new ArgumentException("Invalid driver path.");
            if (Running()) throw new InvalidOperationException("Exit SteamVR before changing drivers.");
            using(var p=new Process()){
                p.StartInfo=new ProcessStartInfo(exe,verb+" \""+driver.TrimEnd('\\','/')+"\"") {
                    WorkingDirectory=Path.GetDirectoryName(exe),UseShellExecute=false,CreateNoWindow=true,
                    RedirectStandardOutput=true,RedirectStandardError=true };
                var sb=new StringBuilder();
                DataReceivedEventHandler read=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)lock(sb)sb.AppendLine(e.Data);};
                p.OutputDataReceived+=read;p.ErrorDataReceived+=read;
                p.Start();p.BeginOutputReadLine();p.BeginErrorReadLine();
                if(!p.WaitForExit(10000))throw new TimeoutException("vrpathreg timed out. Check SteamVR's registered paths before retrying.");
                p.WaitForExit();
                if(p.ExitCode!=0)throw new IOException("vrpathreg returned code "+p.ExitCode+"\r\n"+sb.ToString());

            }
        }
    }
}
