using System;
using System.Threading;
using System.Windows.Forms;
using MiniSQLite.Forms;
using MiniSQLite.Helpers;
using MiniSQLite.Services;

namespace MiniSQLite
{
    internal static class Program
    {
        private const string SelfTestArgument = "--self-test";

        [STAThread]
        private static int Main(string[] args)
        {
            DarkModeHelper.EnableDarkMode();

            if (args != null && args.Length > 0 &&
                string.Equals(args[0], SelfTestArgument, StringComparison.OrdinalIgnoreCase))
            {
                return SelfTestRunner.Run();
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            try
            {
                Application.ThreadExit += Application_ThreadExit;
                Application.ApplicationExit += Application_ApplicationExit;

                ShutdownTrace.Write("Program: before Application.Run");
                Application.Run(new MainForm());
                ShutdownTrace.Write("Program: after Application.Run");
                ShutdownTrace.WriteMarker("after-run");
                return 0;
            }
            catch (Exception exception)
            {
                ShutdownTrace.Write("Program: Application.Run threw " + exception.GetType().Name);
                ShowUnexpectedError(exception);
                return 1;
            }
        }

        private static void Application_ThreadExit(object sender, EventArgs e)
        {
            ShutdownTrace.Write("Program: Application.ThreadExit");
        }

        private static void Application_ApplicationExit(object sender, EventArgs e)
        {
            ShutdownTrace.Write("Program: Application.ApplicationExit");
        }

        private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ShowUnexpectedError(e.Exception);
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ShowUnexpectedError(e.ExceptionObject as Exception);
        }

        private static void ShowUnexpectedError(Exception exception)
        {
            MessageBox.Show(
                "MiniSQLite encountered an unexpected error.\r\n\r\n" +
                DatabaseErrorHelper.GetFriendlyMessage(exception),
                "MiniSQLite",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
