using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace GlucoPC
{
    static class Program
    {
        public static bool Restart;
        public static EventWaitHandle ShowSignal;

        [STAThread]
        static void Main(string[] args)
        {
            bool minimized = args.Any(a => a.Equals("/min", StringComparison.OrdinalIgnoreCase));
            bool created;
            using (var mutex = new Mutex(true, "GlucoPC-single-instance", out created))
            {
                ShowSignal = new EventWaitHandle(false, EventResetMode.AutoReset, "GlucoPC-show-window");
                if (!created)
                {
                    // already running: bring the existing window to the front (unless started by Windows), then exit quietly
                    if (!minimized) ShowSignal.Set();
                    return;
                }
                try
                {
                    Log.I("GlucoPC iniciado" + (minimized ? " (inicio con Windows)" : ""));
                    try { Native.SetProcessDPIAware(); } catch { }
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.ThreadException += (s, e) => Log.E("UI: " + e.Exception);
                    AppDomain.CurrentDomain.UnhandledException += (s, e) => Log.E("Fatal: " + e.ExceptionObject);
                    using (var g = Graphics.FromHwnd(IntPtr.Zero)) OverlayForm.Dpi = g.DpiX / 96f;

                    var settings = AppSettings.Load();
                    I18n.Init(settings.UiLanguage);
                    Theme.Apply(settings);
                    MainForm.OpenAdjust = args.Any(a => a.Equals("/ajuste", StringComparison.OrdinalIgnoreCase));
                    Application.Run(new MainForm(settings, minimized));
                }
                catch (Exception ex)
                {
                    Log.E("Fatal en el inicio: " + ex);
                    MessageBox.Show(I18n.T("GlucoPC no pudo iniciarse:") + "\n" + ex.Message, "GlucoPC", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            if (Restart) Process.Start(Application.ExecutablePath);
        }
    }
}
