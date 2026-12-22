using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace MeaFreeVr
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool cliUninstall = false;
            bool autoLaunch = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--uninstall-mod", StringComparison.OrdinalIgnoreCase))
                    {
                        cliUninstall = true;
                    }
                    else if (string.Equals(arg, "--launch", StringComparison.OrdinalIgnoreCase))
                    {
                        autoLaunch = true;
                    }
                }
            }

            if (cliUninstall)
            {
                try
                {
                    RemoveResult result = StackInstaller.RemoveModInstall(Core.ModStatePath, Core.BackupDirectory);
                    Core.AppendLog("Uninstaller cleanup: removed=" + result.Removed + "; deleted=" + result.DeletedFiles + "; restored=" + result.RestoredFiles, Core.LogPath);
                }
                catch (Exception ex)
                {
                    Core.AppendLog("Uninstaller cleanup failed: " + ex, Core.LogPath);
                }
                return 0;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "MEAFreeVR_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("MEA Free VR is already running.", "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    Core.AppendLog("UI error: " + e.Exception, Core.LogPath);
                    MessageBox.Show(
                        "MEA Free VR hit an unexpected error:\r\n\r\n" + e.Exception.Message,
                        "MEA Free VR",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Core.AppendLog("Unhandled error: " + e.ExceptionObject, Core.LogPath);
                };
                Application.Run(new MainForm(autoLaunch));
            }
            return 0;
        }
    }
}
