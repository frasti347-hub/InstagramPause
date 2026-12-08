INSTAGRAM PAUSE - Windows 10 / 11

GET STARTED
1. Double-click InstagramPause.exe and allow the Windows administrator prompt.
2. Setup copies the app to Program Files and enables Start with Windows.
3. Instagram blocking turns on. Restart Brave once if Instagram was already open.
4. Close the small window to leave the app running in the background.

CONTROL IT
Find the shield icon beside the clock (sometimes inside the ^ hidden-icons menu).
Double-click it to open the controls, or right-click for Pause and Quit.
- Pause blocking: allow Instagram while the app remains open.
- Resume blocking: turn the block back on.
- Quit and unblock: remove this app's block and exit immediately.
- Start with Windows: turn automatic startup on or off.
If startup stays enabled, blocking resumes next time you sign in.
To stop permanently, uncheck Start with Windows, then choose Quit and unblock.
You can reopen C:\Program Files\InstagramPause\InstagramPause.exe at any time.
Running the downloaded installer again enables startup again.

WHAT IT DOES
Adds a clearly marked group of Instagram names to the Windows hosts file.
This affects Brave and other browsers on this computer. It does not read your
browsing history, collect data, close Brave, or require a browser extension.
It covers Instagram's main website and common API/mobile hostnames. Hosts files
cannot use wildcard subdomains; this is a personal focus aid, not an absolute
security barrier. Proxies and some VPN configurations can bypass local rules.
Already loaded pages / existing connections may last until you restart Brave.
Use with one active Windows user session; simultaneous sessions share the block.

ADMINISTRATOR PERMISSION
The app needs an administrator account to edit the hosts file and create an
interactive Windows logon task. First launch needs permission; the scheduled
startup runs using the permission already granted. Manually reopening can ask
again. Standard accounts using someone else's admin credentials are unsupported:
startup would belong to that admin account. This executable is not code-signed;
Windows may show an unknown-publisher or reputation notice.

RECOVERY AND REMOVAL
Use Quit and unblock for normal exit. Force-ending the process, a crash or power
loss can leave its hosts entries in place. Reopen the app and choose Quit and
unblock. An alternative recovery command is:
  "C:\Program Files\InstagramPause\InstagramPause.exe" --unblock
This removes the block and startup task; quit any running instance first.

After disabling startup and quitting, you can delete the InstagramPause folder
in Program Files. Setup creates no service and changes no browser settings.
The original hosts backup is kept at:
  C:\Windows\System32\drivers\etc\hosts.InstagramPause.backup
Normal unblocking removes only the app's own section, preserving other entries.
If the section was edited externally, the app refuses to remove unknown content.
Open the hosts file as administrator and remove only the section between the
BEGIN InstagramPause and END InstagramPause markers. Do not replace the entire
file with an old backup if another app has since added entries.

BUILD AND TEST
Source is included in the optional source archive. Run build.ps1 with PowerShell
on Windows with .NET Framework 4.5+ (included in supported Windows 10/11 setups).
Tests use temporary files and do not alter the real hosts file or startup tasks.
The native startup checks need access to the Windows Task Scheduler service.
16 checks passed, including native startup XML parsing and tray controls. Actual
installation, next-sign-in launch and live Brave blocking have not been tested.
