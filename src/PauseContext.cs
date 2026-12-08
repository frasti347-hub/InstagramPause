using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;

namespace InstagramPause
{
    internal sealed class PauseContext : ApplicationContext
    {
        private readonly IPlatform platform;
        private readonly NotifyIcon tray;
        private readonly ToolStripMenuItem toggle;
        private readonly Form window;
        private readonly Label status;
        private readonly Label error;
        private readonly Button pause;
        private readonly CheckBox startup;
        private bool blocked;
        private bool leaving;
        private bool updating;
        private string startupError = "";
        private string blockingError = "";
        internal bool IsBlocked { get { return blocked; } }
        internal bool HasError { get { return error.Text.Length > 0; } }
        internal Form Window { get { return window; } }

        internal PauseContext(IPlatform platform, bool background)
        {
            this.platform = platform;
            window = new Form {
                Text = "Instagram Pause", ClientSize = new Size(440, 410),
                StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedSingle,
                MaximizeBox = false, BackColor = Color.FromArgb(246, 248, 250),
                Font = new Font("Segoe UI", 10), Icon = SystemIcons.Shield,
                AutoScaleMode = AutoScaleMode.Dpi
            };
            Label title = new Label { Text = "A little room to focus.", Location = new Point(26, 24), AutoSize = true, Font = new Font("Segoe UI", 20, FontStyle.Bold) };
            status = new Label { Location = new Point(28, 79), Size = new Size(386, 30), Font = new Font("Segoe UI", 13, FontStyle.Bold) };
            Label description = new Label { Text = "Blocks Instagram in Brave and other browsers.\r\nIf Instagram was already open, restart Brave once.", Location = new Point(28, 119), Size = new Size(386, 48) };
            pause = new Button { Name = "Pause", Location = new Point(28, 184), Size = new Size(185, 42), FlatStyle = FlatStyle.System };
            Button quit = new Button { Name = "Quit", Text = "Quit and unblock", Location = new Point(225, 184), Size = new Size(185, 42), FlatStyle = FlatStyle.System };
            startup = new CheckBox { Name = "Startup", Text = "Start with Windows", Location = new Point(28, 244), Size = new Size(360, 28) };
            Label hint = new Label { Text = "Closing this window keeps the app in the tray.\r\nFind its shield icon near the clock, under ^.\r\nQuit unblocks now; startup runs it next sign-in.", ForeColor = Color.DimGray, Location = new Point(28, 286), Size = new Size(386, 66) };
            error = new Label { Name = "Error", ForeColor = Color.Firebrick, Location = new Point(28, 354), Size = new Size(386, 46), AutoEllipsis = true };
            window.Controls.AddRange(new Control[] { title, status, description, pause, quit, startup, hint, error });
            ContextMenuStrip menu = new ContextMenuStrip();
            menu.Items.Add("Open Instagram Pause", null, delegate { ShowWindow(); });
            toggle = new ToolStripMenuItem("Pause blocking", null, delegate { ChangeBlocking(!blocked); });
            menu.Items.Add(toggle);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Quit and unblock", null, delegate { Quit(); });
            tray = new NotifyIcon { Text = "Instagram Pause", Icon = SystemIcons.Shield, ContextMenuStrip = menu, Visible = true };
            tray.DoubleClick += delegate { ShowWindow(); };
            pause.Click += delegate { ChangeBlocking(!blocked); };
            quit.Click += delegate { Quit(); };
            startup.CheckedChanged += delegate {
                if (updating) return;
                bool requested = startup.Checked;
                try { platform.SetStartup(requested); startupError = ""; RefreshErrors(); }
                catch (Exception e) {
                    updating = true; startup.Checked = !requested; updating = false;
                    Report(e, true);
                }
            };
            window.FormClosing += delegate(object sender, FormClosingEventArgs e) {
                if (leaving) return;
                if (e.CloseReason == CloseReason.WindowsShutDown || e.CloseReason == CloseReason.TaskManagerClosing) {
                    if (TryUnblock()) { leaving = true; ExitThread(); }
                    else e.Cancel = true;
                } else { e.Cancel = true; window.Hide(); }
            };
            SystemEvents.SessionEnding += SessionEnding;
            updating = true;
            try { startup.Checked = platform.StartupEnabled; }
            catch (Exception e) { Report(e, true); }
            updating = false;
            ChangeBlocking(true);
            if (!background || HasError) ShowWindow();
            else tray.ShowBalloonTip(3500, "Instagram Pause", "Instagram blocking is on. Right-click this icon to pause or quit.", ToolTipIcon.Info);
        }
        private void ShowWindow() { window.Show(); window.WindowState = FormWindowState.Normal; window.Activate(); }
        private void RefreshErrors() { error.Text = (startupError + "\r\n" + blockingError).Trim(); }
        private void Report(Exception e, bool isStartup = false)
        {
            if (isStartup) startupError = "Startup: " + e.Message;
            else blockingError = e.Message;
            RefreshErrors();
            tray.ShowBalloonTip(5000, "Instagram Pause needs attention", e.Message, ToolTipIcon.Warning);
            ShowWindow();
        }
        internal void ChangeBlocking(bool value)
        {
            try {
                platform.SetBlocked(value);
                blocked = value;
                blockingError = "";
                RefreshErrors();
            } catch (Exception e) { Report(e); }
            UpdateState();
        }
        private void UpdateState()
        {
            status.Text = blocked ? "Instagram is blocked" : "Blocking is paused";
            status.ForeColor = blocked ? Color.FromArgb(24, 110, 82) : Color.FromArgb(140, 93, 24);
            toggle.Text = pause.Text = blocked ? "Pause blocking" : "Resume blocking";
            tray.Text = blocked ? "Instagram Pause - blocking is on" : "Instagram Pause - paused";
        }
        private bool TryUnblock()
        {
            try { platform.SetBlocked(false); blocked = false; blockingError = ""; RefreshErrors(); UpdateState(); return true; }
            catch (Exception e) { Report(e); return false; }
        }
        internal bool Quit()
        {
            if (!TryUnblock()) return false;
            leaving = true;
            ExitThread();
            return true;
        }
        private void SessionEnding(object sender, SessionEndingEventArgs e)
        {
            try { platform.SetBlocked(false); } catch { }
        }
        protected override void ExitThreadCore()
        {
            SystemEvents.SessionEnding -= SessionEnding;
            tray.Visible = false;
            tray.ContextMenuStrip.Dispose();
            tray.Dispose();
            window.Dispose();
            base.ExitThreadCore();
        }
    }
}
