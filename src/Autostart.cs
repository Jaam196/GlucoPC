using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace GlucoPC
{
    /// <summary>Start with Windows: shortcut in the user's Startup folder (shown in Task Manager > Startup apps)
    /// plus the classic Run registry entry as a fallback. A second copy exits silently, so both are safe.</summary>
    static class Autostart
    {
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        static string LinkPath { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "GlucoPC.lnk"); } }

        public static bool IsEnabled()
        {
            try
            {
                if (File.Exists(LinkPath)) return true;
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                    return k != null && k.GetValue("GlucoPC") != null;
            }
            catch { return false; }
        }

        public static void Set(bool on)
        {
            string exe = Application.ExecutablePath;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (on) k.SetValue("GlucoPC", "\"" + exe + "\" /min");
                    else k.DeleteValue("GlucoPC", false);
                }
                // make sure Task Manager has not disabled it
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", true))
                    if (k != null && on) k.DeleteValue("GlucoPC", false);
            }
            catch (Exception ex) { Log.E("Autostart registry: " + ex.Message); }
            try
            {
                if (on) CreateShortcut(LinkPath, exe, "/min");
                else if (File.Exists(LinkPath)) File.Delete(LinkPath);
            }
            catch (Exception ex) { Log.E("Autostart shortcut: " + ex.Message); }
        }

        public static void CreateShortcut(string link, string target, string args)
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            object shell = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { link });
            var st = sc.GetType();
            st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            st.InvokeMember("Arguments", BindingFlags.SetProperty, null, sc, new object[] { args });
            st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { Path.GetDirectoryName(target) });
            st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "GlucoPC - glucosa en pantalla" });
            st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
            st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }
    }
}
