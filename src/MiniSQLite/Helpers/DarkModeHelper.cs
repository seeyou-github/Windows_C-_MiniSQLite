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
        private const int PreferredAppModeForceDark = 2;

        public static void EnableDarkMode()
        {
            try
            {
                SetPreferredAppMode(PreferredAppModeForceDark);
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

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
            if (control == null || control.IsDisposed)
            {
                return;
            }

            try
            {
                ApplyExplorerTheme(control.Handle);
            }
            catch (DllNotFoundException)
            {
                return;
            }
            catch (EntryPointNotFoundException)
            {
                return;
            }

            foreach (Control child in control.Controls)
            {
                ApplyExplorerTheme(child);
            }
        }

        public static void ApplyComboBoxDropDown(ComboBox combo)
        {
            if (combo == null || combo.IsDisposed)
            {
                return;
            }

            try
            {
                var info = new ComboBoxInfo();
                info.Size = Marshal.SizeOf(typeof(ComboBoxInfo));
                if (GetComboBoxInfo(combo.Handle, ref info) && info.ListHandle != IntPtr.Zero)
                {
                    ApplyExplorerTheme(info.ListHandle);
                }
            }
            catch (DllNotFoundException)
            {
            }
            catch (EntryPointNotFoundException)
            {
            }
        }

        private static void ApplyExplorerTheme(IntPtr handle)
        {
            if (handle == IntPtr.Zero)
            {
                return;
            }

            AllowDarkModeForWindow(handle, true);
            SetWindowTheme(handle, "DarkMode_Explorer", null);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ComboBoxInfo
        {
            public int Size;
            public Rect ItemRect;
            public Rect ButtonRect;
            public int ButtonState;
            public IntPtr ComboHandle;
            public IntPtr EditHandle;
            public IntPtr ListHandle;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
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

        [DllImport("uxtheme.dll", EntryPoint = "#133")]
        private static extern bool AllowDarkModeForWindow(IntPtr hwnd, bool allow);

        [DllImport("uxtheme.dll", EntryPoint = "#135")]
        private static extern int SetPreferredAppMode(int appMode);

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr hwndCombo, ref ComboBoxInfo info);
    }
}
