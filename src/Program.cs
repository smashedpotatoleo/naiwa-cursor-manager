using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace NaiwaCursorManager
{
    static class Program
    {
        private const string MutexName = "Local\\NaiwaCursorManager_SingleInstance_Mutex";
        private const string ShowEventName = "Local\\NaiwaCursorManager_ShowWindow_Event";

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }

            bool createdNew;
            using (var mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (var showEvent = EventWaitHandle.OpenExisting(ShowEventName))
                        {
                            showEvent.Set();
                        }
                    }
                    catch { }
                    return;
                }

                bool startMinimized = false;
                if (args != null)
                {
                    foreach (string arg in args)
                    {
                        if (string.Equals(arg, "--minimized", StringComparison.OrdinalIgnoreCase))
                        {
                            startMinimized = true;
                        }
                    }
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                using (var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName))
                {
                    var mainForm = new MainForm(startMinimized);
                    var cts = new CancellationTokenSource();

                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        while (!cts.IsCancellationRequested)
                        {
                            if (showEvent.WaitOne(250))
                            {
                                if (!mainForm.IsDisposed && mainForm.IsHandleCreated)
                                {
                                    mainForm.ShowFromTray();
                                }
                            }
                        }
                    });

                    Application.Run(mainForm);
                    cts.Cancel();
                }
            }
        }
    }
}
