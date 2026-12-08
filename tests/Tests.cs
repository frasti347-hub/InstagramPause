using System;
using System.IO;
using System.Text;
using System.Xml;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Security.Principal;
using InstagramPause;

internal static class Tests
{
    private static int failures;
    private static int total;
    internal static void Assert(bool value, string message)
    {
        if (!value) throw new Exception(message);
    }
    internal static void Test(string name, Action body)
    {
        total++;
        try { body(); Console.WriteLine("PASS " + name); }
        catch (Exception e) { failures++; Console.WriteLine("FAIL " + name + ": " + e.Message); }
    }
    [STAThread]
    private static int Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Test("Instagram web and API names have IPv4 and IPv6 blocks", delegate {
            string s = HostsRules.SetBlocked("# original\r\n", true);
            foreach (string host in new[] { "instagram.com", "www.instagram.com", "m.instagram.com", "i.instagram.com", "api.instagram.com" }) {
                Assert(s.Contains("0.0.0.0 " + host + "\r\n"), "Missing IPv4 " + host);
                Assert(s.Contains(":: " + host + "\r\n"), "Missing IPv6 " + host);
            }
        });
        Test("Enable then disable preserves exact original content", delegate {
            foreach (string original in new[] { "", "# comment", "# comment\r\n", "127.0.0.1 localhost\n", "# caf\u00e9\r\n1.2.3.4 internal.test" })
                Assert(HostsRules.SetBlocked(HostsRules.SetBlocked(original, true), false) == original, "Original bytes changed");
        });
        Test("Repeated activation does not accumulate entries", delegate {
            string once = HostsRules.SetBlocked("# original", true);
            Assert(HostsRules.SetBlocked(once, true) == once, "Duplicate block");
        });
        Test("Unblocking preserves edits from another application", delegate {
            string before = "127.0.0.1 localhost\r\n";
            string after = "\r\n10.1.2.3 office.test\r\n";
            Assert(HostsRules.SetBlocked(HostsRules.SetBlocked(before, true) + after, false) == before + after, "Other app edit lost");
        });
        Test("An incomplete owned block is refused instead of deleting other content", delegate {
            bool refused = false;
            try { HostsRules.SetBlocked("# original\r\n# BEGIN InstagramPause managed block\r\n10.0.0.1 office.test", false); }
            catch (InvalidDataException) { refused = true; }
            Assert(refused, "Malformed block was accepted");
        });
        Test("Real file updates preserve bytes and make a recovery backup", delegate {
            string dir = Path.Combine(Path.GetTempPath(), "InstagramPauseTests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try {
                string path = Path.Combine(dir, "hosts");
                byte[] original = new byte[] { 35, 32, 99, 97, 102, 233, 13, 10 };
                File.WriteAllBytes(path, original);
                HostsFile file = new HostsFile(path);
                file.SetBlocked(true);
                Assert(File.ReadAllText(path).Contains("www.instagram.com"), "File never blocked");
                file.SetBlocked(false);
                Assert(Convert.ToBase64String(File.ReadAllBytes(path)) == Convert.ToBase64String(original), "Encoding changed");
                Assert(File.Exists(path + ".InstagramPause.backup"), "No backup");
                Assert(Convert.ToBase64String(File.ReadAllBytes(path + ".InstagramPause.backup")) == Convert.ToBase64String(original), "Wrong backup");
            } finally { Directory.Delete(dir, true); }
        });
        Test("Startup task runs interactively for the right user and survives battery operation", delegate {
            string executable = @"C:\Program Files\A & B\InstagramPause.exe";
            XmlDocument doc = new XmlDocument();
            doc.LoadXml(StartupTask.BuildXml("S-1-5-21-123", executable));
            XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("t", "http://schemas.microsoft.com/windows/2004/02/mit/task");
            Func<string, string> value = delegate(string xpath) { return doc.SelectSingleNode(xpath, ns).InnerText; };
            Assert(value("//t:LogonTrigger/t:UserId") == "S-1-5-21-123", "Wrong logon user");
            Assert(value("//t:Principal/t:UserId") == "S-1-5-21-123", "Wrong execution user");
            Assert(value("//t:LogonType") == "InteractiveToken", "Invisible tray session");
            Assert(value("//t:RunLevel") == "HighestAvailable", "Cannot update hosts at logon");
            Assert(value("//t:Command") == executable, "Escaping damaged the executable path");
            Assert(value("//t:DisallowStartIfOnBatteries") == "false", "Would not start on battery");
            Assert(value("//t:StopIfGoingOnBatteries") == "false", "Would stop on battery");
            Assert(value("//t:ExecutionTimeLimit") == "PT0S", "Would stop after default timeout");
        });
        Test("UTF8 BOM and unrelated non-ASCII bytes survive a real file roundtrip", delegate {
            string path = Path.GetTempFileName();
            try {
                byte[] original = new byte[] { 239, 187, 191, 35, 32, 195, 169, 10 };
                File.WriteAllBytes(path, original);
                HostsFile file = new HostsFile(path);
                file.SetBlocked(true); file.SetBlocked(false);
                Assert(Convert.ToBase64String(File.ReadAllBytes(path)) == Convert.ToBase64String(original), "UTF8 content changed");
            } finally { File.Delete(path); File.Delete(path + ".InstagramPause.backup"); }
        });
        Test("An unsupported hosts encoding is rejected without changing the file", delegate {
            string path = Path.GetTempFileName();
            try {
                byte[] original = Encoding.Unicode.GetBytes("# original\r\n");
                File.WriteAllBytes(path, original);
                bool refused = false;
                try { new HostsFile(path).SetBlocked(true); } catch (InvalidDataException) { refused = true; }
                Assert(refused, "UTF16 file was accepted");
                Assert(Convert.ToBase64String(File.ReadAllBytes(path)) == Convert.ToBase64String(original), "Rejected file changed");
            } finally { File.Delete(path); File.Delete(path + ".InstagramPause.backup"); }
        });
        Test("Window controls pause, resume, change startup, and quit with actual file cleanup", delegate {
            WithWindow(delegate(PauseContext context, TestPlatform platform) {
                Assert(context.IsBlocked && File.ReadAllText(platform.Path).Contains("www.instagram.com"), "Not blocked on launch");
                context.Window.Show(); Application.DoEvents();
                Button pause = (Button)context.Window.Controls["Pause"];
                pause.PerformClick();
                Assert(!context.IsBlocked && File.ReadAllText(platform.Path) == "# original", "Pause did not unblock");
                pause.PerformClick();
                Assert(context.IsBlocked && File.ReadAllText(platform.Path).Contains("www.instagram.com"), "Resume did not block");
                ((CheckBox)context.Window.Controls["Startup"]).Checked = false;
                Assert(!platform.StartupEnabled, "Startup was not disabled");
                using (Bitmap bitmap = new Bitmap(context.Window.Width, context.Window.Height)) {
                    context.Window.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                    bitmap.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "preview.png"));
                }
                Assert(context.Quit(), "Quit failed");
                Assert(context.Window.IsDisposed && File.ReadAllText(platform.Path) == "# original", "Quit left block or window behind");
            });
        });
        Test("Closing the window keeps the background blocker alive", delegate {
            WithWindow(delegate(PauseContext context, TestPlatform platform) {
                context.Window.Show(); Application.DoEvents(); context.Window.Close();
                Assert(!context.Window.IsDisposed && !context.Window.Visible && context.IsBlocked, "Window close stopped the app");
            });
        });
        Test("Failed unblocking keeps controls alive so the user can retry", delegate {
            WithWindow(delegate(PauseContext context, TestPlatform platform) {
                platform.FailWrite = true;
                Assert(!context.Quit(), "Quit falsely reported success");
                Assert(context.HasError && context.IsBlocked && !context.Window.IsDisposed, "Lost ability to retry");
                platform.FailWrite = false;
                Assert(context.Quit() && File.ReadAllText(platform.Path) == "# original", "Retry did not recover");
            });
        });
        Test("Failed startup change restores checkbox and reports failure", delegate {
            WithWindow(delegate(PauseContext context, TestPlatform platform) {
                platform.FailStartup = true;
                ((CheckBox)context.Window.Controls["Startup"]).Checked = false;
                Assert(((CheckBox)context.Window.Controls["Startup"]).Checked && platform.StartupEnabled && context.HasError, "Startup failure was hidden");
            });
        });
        Test("A startup-query failure remains visible after successful block changes", delegate {
            WithWindow(delegate(PauseContext context, TestPlatform platform) {
                Assert(context.IsBlocked && context.HasError, "Startup error was erased by successful blocking");
                context.ChangeBlocking(false);
                Assert(context.HasError, "Pausing erased the unresolved startup error");
            }, true);
        });
        Test("Windows Task Scheduler accepts the startup XML without registering a task", delegate {
            object scheduler = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
            object definition = null;
            object actions = null;
            object action = null;
            try {
                ((dynamic)scheduler).Connect();
                definition = ((dynamic)scheduler).NewTask(0);
                ((dynamic)definition).XmlText = StartupTask.BuildXml(WindowsIdentity.GetCurrent().User.Value, @"C:\Program Files\InstagramPause\InstagramPause.exe");
                actions = ((dynamic)definition).Actions;
                action = ((dynamic)actions)[1];
                Assert(((dynamic)action).Path == @"C:\Program Files\InstagramPause\InstagramPause.exe", "Native task parser rejected the executable");
                Assert(((dynamic)action).Arguments == "--background", "Native task parser lost the background flag");
            } finally {
                foreach (object item in new[] { action, actions, definition, scheduler }) if (item != null) Marshal.ReleaseComObject(item);
            }
        });
        Test("Native task lookup distinguishes a missing task from other failures", delegate {
            using (SchedulerSession session = new SchedulerSession()) {
                bool missing = false;
                try { session.Folder.GetTask("InstagramPause-Nonexistent-" + Guid.NewGuid().ToString("N")); }
                catch (Exception e) { missing = e.HResult == unchecked((int)0x80070002); }
                Assert(missing, "Windows returned an unexpected missing-task result");
            }
        });
        Console.WriteLine(total + " tests; " + failures + " failed.");
        return failures == 0 ? 0 : 1;
    }
    private static void WithWindow(Action<PauseContext, TestPlatform> action, bool failStartupRead = false)
    {
        TestPlatform platform = new TestPlatform();
        platform.FailStartupRead = failStartupRead;
        PauseContext context = null;
        try { context = new PauseContext(platform, true); action(context, platform); }
        finally {
            platform.FailWrite = false;
            if (context != null && !context.Window.IsDisposed) context.Quit();
            File.Delete(platform.Path); File.Delete(platform.Path + ".InstagramPause.backup");
        }
    }
    private sealed class TestPlatform : IPlatform
    {
        internal readonly string Path = System.IO.Path.GetTempFileName();
        internal bool FailWrite;
        internal bool FailStartup;
        internal bool FailStartupRead;
        private bool startup = true;
        internal TestPlatform() { File.WriteAllText(Path, "# original"); }
        public void SetBlocked(bool blocked) {
            if (FailWrite) throw new IOException("Simulated access denied; please retry.");
            new HostsFile(Path).SetBlocked(blocked);
        }
        public bool StartupEnabled { get { if (FailStartupRead) throw new IOException("Cannot read startup status."); return startup; } }
        public void SetStartup(bool enabled) {
            if (FailStartup) throw new IOException("Simulated Task Scheduler failure.");
            startup = enabled;
        }
    }
}
