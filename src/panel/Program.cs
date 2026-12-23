using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("SteamVR 3DoF Lock")]
[assembly: AssemblyProduct("SteamVR 3DoF Lock")]
[assembly: AssemblyDescription("Rotation-only headset tracking for seated SteamVR simulators. Built with AI vibe coding.")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace SteamVrLock {
    internal static class Program {
        [STAThread]
        static int Main(string[] args) {
            try {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if (args.Length==2 && args[0]=="--preview") {
                    // The example renderer never opens the driver channel or registers shortcuts.
                    using (var preview = new MainForm(true)) preview.SaveExample(args[1]);
                    return 0;
                }
                bool created;
                using (var mutex = new Mutex(true, @"Local\DS3Panel_v1", out created)) {
                    if (!created) {
                        MessageBox.Show("Close the existing 3DoF Lock or DS3 panel first.", MainForm.AppTitle);
                        return 1;
                    }
                    try {
                        using(var window=new MainForm(false)) Application.Run(window);
                    } finally { mutex.ReleaseMutex(); }
                }
                return 0;
            } catch (Exception ex) {
                if (args.Length!=0) return 1;
                MessageBox.Show(ex.Message,MainForm.AppTitle,MessageBoxButtons.OK,MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
