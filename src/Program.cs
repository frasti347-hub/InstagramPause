using System;
using System.Diagnostics;
using System.IO;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Instagram Pause")]
[assembly: System.Reflection.AssemblyDescription("A reversible Instagram blocker for Windows")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace InstagramPause
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool background = Array.IndexOf(args, "--background") >= 0;
            bool cleanup = Array.IndexOf(args, "--unblock") >= 0;
            try {
                WindowsPrincipal principal = new WindowsPrincipal(WindowsIdentity.GetCurrent());
                if (!principal.IsInRole(WindowsBuiltInRole.Administrator)) {
                    ProcessStartInfo elevation = new ProcessStartInfo(Application.ExecutablePath, cleanup ? "--unblock" : (background ? "--background" : ""));
                    elevation.UseShellExecute = true;
                    elevation.Verb = "runas";
                    Process.Start(elevation);
                    return;
                }
                using (Mutex mutex = new Mutex(false, @"Local\InstagramPause-App-v1")) {
                    bool acquired;
                    try { acquired = mutex.WaitOne(0); } catch (AbandonedMutexException) { acquired = true; }
                    if (!acquired) {
                        MessageBox.Show("Instagram Pause is already running. Open its icon near the Windows clock (it may be inside the ^ menu). Right-click it to pause or quit and unblock.", "Instagram Pause", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    try {
                        string installed = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"InstagramPause\InstagramPause.exe");
                        WindowsPlatform platform = new WindowsPlatform(installed);
                        if (cleanup) {
                            platform.SetBlocked(false);
                            platform.SetStartup(false);
                            MessageBox.Show("Instagram Pause's block and automatic startup have been removed.", "Instagram Pause");
                            return;
                        }
                        if (!String.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(installed), StringComparison.OrdinalIgnoreCase)) {
                            string folder = Path.GetDirectoryName(installed);
                            Directory.CreateDirectory(folder);
                            if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) throw new IOException("The installation folder is a link. Choose a normal Program Files folder before installing.");
                            File.Copy(Application.ExecutablePath, installed, true);
                            try { platform.SetStartup(true); }
                            catch (Exception e) { MessageBox.Show("The app was installed, but automatic startup could not be enabled. You can try again using Start with Windows.\r\n\r\n" + e.Message, "Instagram Pause", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                            mutex.ReleaseMutex();
                            Process.Start(new ProcessStartInfo(installed) { UseShellExecute = true });
                            return;
                        }
                        Application.Run(new PauseContext(platform, background));
                    } finally {
                        try { mutex.ReleaseMutex(); } catch (ApplicationException) { }
                    }
                }
            } catch (System.ComponentModel.Win32Exception e) {
                MessageBox.Show(e.NativeErrorCode == 1223 ? "Setup was cancelled. Instagram Pause needs administrator permission to manage its local block." : e.Message, "Instagram Pause", MessageBoxButtons.OK, MessageBoxIcon.Information);
            } catch (Exception e) {
                MessageBox.Show("Instagram Pause could not finish.\r\n\r\n" + e.Message + "\r\n\r\nIf a block remains, reopen the app and choose Quit and unblock.", "Instagram Pause", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
