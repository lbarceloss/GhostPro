using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;

namespace GhostPro
{
    public partial class App : Application
    {
        public static ViewerWindow ViewWindow;
        public static OverlayWindow Overlay { get; set; }
        protected override void OnStartup(StartupEventArgs e)
        {
            if (e.Args.Contains("--ghosted"))
            {
                base.OnStartup(e);
                return;
            }

            var rng = new Random();
            const string letters = "abcdefghijklmnopqrstuvwxyz";
            const string alphaNum = "abcdefghijklmnopqrstuvwxyz0123456789";
            char[] name = new char[8];
            name[0] = letters[rng.Next(letters.Length)];
            for (int i = 1; i < 8; i++)
                name[i] = alphaNum[rng.Next(alphaNum.Length)];
            string randomName = new string(name);

            string tempDir = Path.Combine(Path.GetTempPath(), "GhostPro");
            Directory.CreateDirectory(tempDir);

            CleanOldGhosts(tempDir);

            string ghostPath = Path.Combine(tempDir, randomName + ".exe");
            string currentExe = Process.GetCurrentProcess().MainModule.FileName;

            try
            {
                File.Copy(currentExe, ghostPath, true);
            }
            catch
            {
                base.OnStartup(e);
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = ghostPath,
                    Arguments = "--ghosted",
                    UseShellExecute = true,
                    Verb = "runas"                });
            }
            catch
            {
                base.OnStartup(e);
                return;
            }

            Environment.Exit(0);
        }

        private void CleanOldGhosts(string tempDir)
        {
            try
            {
                foreach (var file in Directory.GetFiles(tempDir, "*.exe"))
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }
    }
}
