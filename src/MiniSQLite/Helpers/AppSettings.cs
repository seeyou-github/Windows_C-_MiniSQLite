using System;
using System.Configuration;
using System.Drawing;
using System.Globalization;

namespace MiniSQLite.Helpers
{
    internal static class AppSettings
    {
        public static Color GetColor(string key, Color fallback)
        {
            string value = ConfigurationManager.AppSettings[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            string text = value.Trim();
            if (text.Length == 0)
            {
                return fallback;
            }

            if (text[0] == '#')
            {
                try
                {
                    return ColorTranslator.FromHtml(text);
                }
                catch (ArgumentException)
                {
                    return fallback;
                }
            }

            string[] parts = text.Split(',');
            if (parts.Length == 3)
            {
                int red;
                int green;
                int blue;
                if (int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out red) &&
                    int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out green) &&
                    int.TryParse(parts[2].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out blue) &&
                    IsRgbComponent(red) && IsRgbComponent(green) && IsRgbComponent(blue))
                {
                    return Color.FromArgb(red, green, blue);
                }
            }

            Color named = Color.FromName(text);
            return named.IsEmpty ? fallback : named;
        }

        public static Size GetWindowSize(Size fallback)
        {
            Size size = GetSize("WindowSize", fallback);
            int width = GetPositiveInt("WindowWidth", size.Width);
            int height = GetPositiveInt("WindowHeight", size.Height);
            return new Size(width, height);
        }

        private static Size GetSize(string key, Size fallback)
        {
            string value = ConfigurationManager.AppSettings[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            string[] parts = value.Split(',');
            if (parts.Length != 2)
            {
                return fallback;
            }

            int width;
            int height;
            if (int.TryParse(parts[0].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out width) &&
                int.TryParse(parts[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out height) &&
                width > 0 && height > 0)
            {
                return new Size(width, height);
            }

            return fallback;
        }

        private static int GetPositiveInt(string key, int fallback)
        {
            string value = ConfigurationManager.AppSettings[key];
            if (string.IsNullOrWhiteSpace(value))
            {
                return fallback;
            }

            int parsed;
            if (int.TryParse(value.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed) &&
                parsed > 0)
            {
                return parsed;
            }

            return fallback;
        }

        private static bool IsRgbComponent(int value)
        {
            return value >= 0 && value <= 255;
        }
    }
}
