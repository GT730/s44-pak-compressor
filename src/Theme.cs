// ============================================================================
// Theme.cs - 颜色 / 字体 / DPI / 圆角窗口
//   Win11: DWM 圆角；Win10: 用 Region 切圆角降级
//   深浅色跟随系统 AppsUseLightTheme
// ============================================================================
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace S44PakCompressor
{
    public static class Theme
    {
        public static bool Dark;
        public static Color Bg, Card, Border, Text, Sub, Accent, AccentText, LogBg, Hover, ButtonBg;
        public static string FontName = "Segoe UI";
        public static float DpiScale = 1f;

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        public static extern int SetWindowTheme(IntPtr hWnd, string subApp, string subIdList);

        public static void Init()
        {
            string forced = null;
            try { forced = Environment.GetEnvironmentVariable("S44_THEME"); } catch { }
            if (string.Equals(forced, "dark", StringComparison.OrdinalIgnoreCase)) Dark = true;
            else if (string.Equals(forced, "light", StringComparison.OrdinalIgnoreCase)) Dark = false;
            else Dark = !IsLightTheme();
            if (Dark)
            {
                Bg = Color.FromArgb(0x20, 0x20, 0x20);
                Card = Color.FromArgb(0x2B, 0x2B, 0x2B);
                Border = Color.FromArgb(0x3A, 0x3A, 0x3A);
                Text = Color.FromArgb(0xF5, 0xF5, 0xF5);
                Sub = Color.FromArgb(0xB0, 0xB0, 0xB0);
                Accent = Color.FromArgb(0x4C, 0xC2, 0xFF);
                AccentText = Color.FromArgb(0x10, 0x20, 0x28);
                LogBg = Color.FromArgb(0x1A, 0x1A, 0x1A);
                Hover = Color.FromArgb(0x33, 0x33, 0x33);
                ButtonBg = Color.FromArgb(0x35, 0x35, 0x35);
            }
            else
            {
                Bg = Color.FromArgb(0xF3, 0xF3, 0xF3);
                Card = Color.FromArgb(0xFF, 0xFF, 0xFF);
                Border = Color.FromArgb(0xE2, 0xE2, 0xE2);
                Text = Color.FromArgb(0x1B, 0x1B, 0x1B);
                Sub = Color.FromArgb(0x6B, 0x6B, 0x6B);
                Accent = Color.FromArgb(0x0F, 0x6C, 0xBD);
                AccentText = Color.White;
                LogBg = Color.FromArgb(0xFA, 0xFA, 0xFA);
                Hover = Color.FromArgb(0xE8, 0xF1, 0xFB);
                ButtonBg = Color.FromArgb(0xEC, 0xEC, 0xEC);
            }
            FontName = HasFont("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
        }

        public static Font F(float size)
        {
            return new Font(FontName, size, FontStyle.Regular, GraphicsUnit.Point);
        }

        public static Font FB(float size)
        {
            return new Font(FontName, size, FontStyle.Bold, GraphicsUnit.Point);
        }

        public static int S(int px)
        {
            return (int)Math.Round(px * DpiScale);
        }

        public static GraphicsPath Round(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = Math.Max(1, radius * 2);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Win11 圆角 + 背景；Win10 返回 false 由调用方用 Region 降级。</summary>
        public static bool ApplyWin11Chrome(IntPtr hwnd)
        {
            try
            {
                if (Environment.OSVersion.Version.Major < 10) return false;
                int build = Environment.OSVersion.Version.Build;
                if (build < 22000) return false;
                int corner = 2;   // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33, ref corner, sizeof(int));
                return true;
            }
            catch { return false; }
        }

        static bool IsLightTheme()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("AppsUseLightTheme");
                        if (v is int) return (int)v != 0;
                    }
                }
            }
            catch { }
            return true;
        }

        static bool HasFont(string name)
        {
            try
            {
                using (var fc = new InstalledFontCollection())
                {
                    foreach (FontFamily f in fc.Families)
                        if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)) return true;
                }
            }
            catch { }
            return false;
        }
    }
}
