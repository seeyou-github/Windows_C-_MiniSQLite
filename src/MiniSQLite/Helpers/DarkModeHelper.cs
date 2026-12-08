using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace MiniSQLite.Helpers
{
    internal static class DarkModeHelper
    {
        private const int ImmersiveDarkModeOld = 19;
        private const int ImmersiveDarkMode = 20;
        private const int AttributeSize = 4;

        public static void EnableDarkTitleBar(Form form)
        {
            if (form == null)
            {
                return;
            }

            try
            {
                int enabled = 1;
                int result = DwmSetWindowAttribute(
                    form.Handle,
                    ImmersiveDarkMode,
                    ref enabled,
                    AttributeSize);

                if (result != 0)
                {
                    DwmSetWindowAttribute(
                        form.Handle,
                        ImmersiveDarkModeOld,
                        ref enabled,
                        AttributeSize);
                }
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        public static void ApplyExplorerTheme(Control control)
        {
            if (control == null)
            {
                return;
            }

            try
            {
                IntPtr handle = control.Handle;
                if (handle != IntPtr.Zero)
                {
                    SetWindowTheme(handle, "DarkMode_Explorer", null);
                }
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int attribute,
            ref int value,
            int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(
            IntPtr hwnd,
            string subAppName,
            string subIdList);
    }
}
