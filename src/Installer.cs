using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GlucoPC
{
    /// <summary>Per-user install done by GlucoPC.exe itself (no scripts, no administrator rights):
    /// copy to %LOCALAPPDATA%\Programs\GlucoPC, Start menu and desktop shortcuts, start with Windows,
    /// and an entry in Windows' installed apps list whose "Uninstall" runs "GlucoPC.exe /uninstall".</summary>
    static class Installer
    {
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\GlucoPC";
        /// <summary>Files left in the install folder by the old script installer.</summary>
        static readonly string[] LegacyFiles = { "instalar.ps1", "Desinstalar.bat", "LEEME.md" };

        public static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "GlucoPC"); } }
        public static string Exe { get { return Path.Combine(Dir, "GlucoPC.exe"); } }
        static string MenuLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "GlucoPC.lnk"); } }
        static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "GlucoPC.lnk"); } }
        static string Version { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }

        /// <summary>This copy is the installed one.</summary>
        public static bool RunningInstalled
        {
            get
            {
                try { return string.Equals(Path.GetFullPath(Application.ExecutablePath), Path.GetFullPath(Exe), StringComparison.OrdinalIgnoreCase); }
                catch { return false; }
            }
        }

        /// <summary>Copies this program to the install folder and registers it. Returns the installed exe.</summary>
        public static string Install(AppSettings s)
        {
            Directory.CreateDirectory(Dir);
            if (!RunningInstalled) File.Copy(Application.ExecutablePath, Exe, true);
            Register();
            s.StartWithWindows = true;
            s.InstallOffered = true;
            s.Save();
            Autostart.Set(true, Exe);
            Log.I("Instalado en " + Dir);
            return Exe;
        }

        /// <summary>Shortcuts and the installed apps entry; removes files of the old script installer.</summary>
        static void Register()
        {
            foreach (var l in new[] { MenuLink, DesktopLink })
            {
                try { Shortcut.Create(l, Exe, "", "GlucoPC"); }
                catch (Exception ex) { Log.E("Shortcut " + l + ": " + ex.Message); }
            }
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(UninstallKey))
                {
                    k.SetValue("DisplayName", "GlucoPC");
                    k.SetValue("DisplayVersion", Version);
                    k.SetValue("Publisher", "GlucoPC contributors");
                    k.SetValue("DisplayIcon", Exe + ",0");
                    k.SetValue("InstallLocation", Dir);
                    k.SetValue("UninstallString", "\"" + Exe + "\" /uninstall");
                    k.SetValue("URLInfoAbout", "https://github.com/Jaam196/GlucoPC");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", (int)(new FileInfo(Exe).Length / 1024), RegistryValueKind.DWord);
                }
            }
            catch (Exception ex) { Log.E("Uninstall entry: " + ex.Message); }
            DeleteLegacyFiles();
        }

        /// <summary>At start-up of the installed copy: adds what the old script installer did not create
        /// (installed apps entry) and keeps the shown version up to date.</summary>
        public static void Repair()
        {
            if (!RunningInstalled) return;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(UninstallKey, false))
                    if (k != null && (k.GetValue("DisplayVersion") as string) == Version) return;
                Register();
            }
            catch (Exception ex) { Log.E("Install repair: " + ex.Message); }
        }

        static void DeleteLegacyFiles()
        {
            foreach (var f in LegacyFiles)
            {
                try { string p = Path.Combine(Dir, f); if (File.Exists(p)) File.Delete(p); } catch { }
            }
        }

        /// <summary>"GlucoPC.exe /uninstall" (from Windows' installed apps): asks, closes the running copy,
        /// removes everything except the user's settings and history.</summary>
        public static void RunUninstall()
        {
            var s = AppSettings.Load();
            I18n.Init(s.UiLanguage);
            if (MessageBox.Show(I18n.T("¿Desinstalar GlucoPC?\n\nTu configuración y tu historial se conservan en {0}.", Paths.Dir),
                "GlucoPC", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            CloseRunning();
            Uninstall();
            ForgetInstall();
            MessageBox.Show(I18n.T("GlucoPC se ha desinstalado."), "GlucoPC", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Settings and history are kept after uninstalling, but not the install choices: a copy opened
        /// later asks again whether to install, and does not put itself back in Windows start-up.
        /// Reloaded here because the running copy saved its settings when it closed.</summary>
        static void ForgetInstall()
        {
            try
            {
                var s = AppSettings.Load();
                s.InstallOffered = false;
                s.StartWithWindows = false;
                s.Save();
            }
            catch (Exception ex) { Log.E("Reset install settings: " + ex.Message); }
        }

        /// <summary>Asks the running copy to exit normally (it saves first) and waits for it.</summary>
        static void CloseRunning()
        {
            try
            {
                EventWaitHandle ev;
                if (EventWaitHandle.TryOpenExisting(Program.ExitSignalName, out ev)) using (ev) ev.Set();
                int me = Process.GetCurrentProcess().Id;
                foreach (var p in Process.GetProcessesByName("GlucoPC"))
                    using (p) if (p.Id != me) p.WaitForExit(15000);
            }
            catch (Exception ex) { Log.E("Close running copy: " + ex.Message); }
        }

        static void Uninstall()
        {
            Autostart.Set(false);
            foreach (var l in new[] { MenuLink, DesktopLink })
            {
                try { if (File.Exists(l)) File.Delete(l); } catch (Exception ex) { Log.E("Remove " + l + ": " + ex.Message); }
            }
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); }
            catch (Exception ex) { Log.E("Remove uninstall entry: " + ex.Message); }
            DeleteLegacyFiles();
            try
            {
                if (File.Exists(Exe))
                {
                    // a running program cannot delete itself, but it can be moved: Windows cleans the temp folder later
                    if (RunningInstalled) File.Move(Exe, Path.Combine(Path.GetTempPath(), "GlucoPC-uninstalled-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".exe"));
                    else File.Delete(Exe);
                }
                if (Directory.Exists(Dir) && Directory.GetFileSystemEntries(Dir).Length == 0) Directory.Delete(Dir);
            }
            catch (Exception ex) { Log.E("Remove program files: " + ex.Message); }
            Log.I("Desinstalado");
        }
    }
}
