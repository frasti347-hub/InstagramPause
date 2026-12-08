using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Principal;

namespace InstagramPause
{
    internal interface IPlatform
    {
        void SetBlocked(bool blocked);
        bool StartupEnabled { get; }
        void SetStartup(bool enabled);
    }

    internal static class StartupTask
    {
        internal static string BuildXml(string sid, string executable)
        {
            return "<?xml version=\"1.0\" encoding=\"UTF-16\"?>" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                "<RegistrationInfo><Description>Instagram Pause: personal Instagram blocker with a tray icon. Quit and unblock from its menu.</Description></RegistrationInfo>" +
                "<Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + SecurityElement.Escape(sid) + "</UserId></LogonTrigger></Triggers>" +
                "<Principals><Principal id=\"User\"><UserId>" + SecurityElement.Escape(sid) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
                "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><AllowHardTerminate>true</AllowHardTerminate><StartWhenAvailable>true</StartWhenAvailable>" +
                "<Enabled>true</Enabled><ExecutionTimeLimit>PT0S</ExecutionTimeLimit></Settings>" +
                "<Actions Context=\"User\"><Exec><Command>" + SecurityElement.Escape(executable) + "</Command><Arguments>--background</Arguments></Exec></Actions></Task>";
        }
    }

    internal sealed class WindowsPlatform : IPlatform
    {
        private readonly HostsFile hosts = new HostsFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts"));
        private readonly string executable;
        private readonly string sid = WindowsIdentity.GetCurrent().User.Value;
        internal WindowsPlatform(string executable) { this.executable = executable; }
        public void SetBlocked(bool blocked) { hosts.SetBlocked(blocked); DnsFlushResolverCache(); }
        public bool StartupEnabled {
            get {
                using (SchedulerSession session = new SchedulerSession()) {
                    object task = null;
                    try {
                        task = session.Folder.GetTask(TaskName);
                        return ((dynamic)task).Enabled;
                    } catch (Exception e) {
                        if (e.HResult == unchecked((int)0x80070002)) return false;
                        throw;
                    } finally { if (task != null) Marshal.ReleaseComObject(task); }
                }
            }
        }
        private string TaskName { get { return "InstagramPause-" + sid; } }
        public void SetStartup(bool enabled)
        {
            using (SchedulerSession session = new SchedulerSession()) {
                if (!enabled) {
                    try { session.Folder.DeleteTask(TaskName, 0); }
                    catch (Exception e) { if (e.HResult != unchecked((int)0x80070002)) throw; }
                    return;
                }
                // Pass XML directly to Windows: no writable intermediate script or file.
                object task = session.Folder.RegisterTask(TaskName, StartupTask.BuildXml(sid, executable), 6, sid, null, 3, null);
                if (task != null) Marshal.ReleaseComObject(task);
            }
        }
        [DllImport("dnsapi.dll", SetLastError = true)]
        private static extern bool DnsFlushResolverCache();
    }

    internal sealed class SchedulerSession : IDisposable
    {
        private readonly object service;
        internal dynamic Folder { get; private set; }
        internal SchedulerSession()
        {
            service = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            try {
                ((dynamic)service).Connect();
                Folder = ((dynamic)service).GetFolder(@"\");
            } catch { Marshal.ReleaseComObject(service); throw; }
        }
        public void Dispose()
        {
            if (Folder != null) { Marshal.ReleaseComObject((object)Folder); Folder = null; }
            Marshal.ReleaseComObject(service);
        }
    }
}
