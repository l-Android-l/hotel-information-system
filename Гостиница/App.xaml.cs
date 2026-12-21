using MaterialDesignThemes.Wpf;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Гостиница
{
    public partial class App : Application
    {
        public static void SaveTheme(string theme)
        {
            Гостиница.Properties.Settings.Default.AppTheme = theme;
            Гостиница.Properties.Settings.Default.Save();
        }

        public static string LoadTheme()
        {
            var val = Гостиница.Properties.Settings.Default.AppTheme;
            return string.IsNullOrEmpty(val) ? "Light" : val;
        }

        private static void Set(string key, string color)
        {
            Application.Current.Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        }

        public static void UpdateResources(Dictionary<string, Color> dict)
        {
            Application.Current.Resources["PrimaryBrush"] = new SolidColorBrush(dict["PrimaryColor"]);
            Application.Current.Resources["BackgroundBrush"] = new SolidColorBrush(dict["BackgroundColor"]);
            Application.Current.Resources["PanelBrush"] = new SolidColorBrush(dict["PanelColor"]);
            Application.Current.Resources["HeaderBrush"] = new SolidColorBrush(dict["HeaderColor"]);
            Application.Current.Resources["AccentBrush"] = new SolidColorBrush(dict["AccentColor"]);
            Application.Current.Resources["CardBorderBrush"] = new SolidColorBrush(dict["CardBorderColor"]);
            Application.Current.Resources["MutedBrush"] = new SolidColorBrush(dict["MutedColor"]);
            Application.Current.Resources["SubtleBrush"] = new SolidColorBrush(dict["SubtleColor"]);
            if (dict.TryGetValue("ScrollThumbColor", out var thumb)) Application.Current.Resources["ScrollThumbBrush"] = new SolidColorBrush(thumb);
            if (dict.TryGetValue("ScrollThumbHoverColor", out var thumbHover)) Application.Current.Resources["ScrollThumbHoverBrush"] = new SolidColorBrush(thumbHover);

            if (dict.TryGetValue("DP_BackgroundColor", out var dpBg)) Application.Current.Resources["DP_BackgroundBrush"] = new SolidColorBrush(dpBg);
            if (dict.TryGetValue("DP_PanelColor", out var dpPanel)) Application.Current.Resources["DP_PanelBrush"] = new SolidColorBrush(dpPanel);
            if (dict.TryGetValue("DP_AccentColor", out var dpAccent)) Application.Current.Resources["DP_AccentBrush"] = new SolidColorBrush(dpAccent);
            if (dict.TryGetValue("DP_ForegroundColor", out var dpFore)) Application.Current.Resources["DP_ForegroundBrush"] = new SolidColorBrush(dpFore);
        }

        public static void ApplyTheme(string theme)
        {
            var dict = new Dictionary<string, Color>();
            bool isDark = string.Equals(theme, "Dark", StringComparison.OrdinalIgnoreCase);

            if (isDark)
            {
                dict["PrimaryColor"] = (Color)ColorConverter.ConvertFromString("#FF4C8DFF");
                dict["AccentColor"] = (Color)ColorConverter.ConvertFromString("#FF38B6FF");
                dict["BackgroundColor"] = (Color)ColorConverter.ConvertFromString("#FF16161B");
                dict["PanelColor"] = (Color)ColorConverter.ConvertFromString("#FF23232B");
                dict["HeaderColor"] = (Color)ColorConverter.ConvertFromString("#FFF2F5FA");
                dict["CardBorderColor"] = (Color)ColorConverter.ConvertFromString("#FF383844");
                dict["MutedColor"] = (Color)ColorConverter.ConvertFromString("#FFA0A9B8");
                dict["SubtleColor"] = (Color)ColorConverter.ConvertFromString("#FF2B2B34");
                dict["ScrollThumbColor"] = (Color)ColorConverter.ConvertFromString("#FF4A5361");
                dict["ScrollThumbHoverColor"] = (Color)ColorConverter.ConvertFromString("#FF6B7688");

                dict["DP_BackgroundColor"] = (Color)ColorConverter.ConvertFromString("#FF1F2326");
                dict["DP_PanelColor"] = (Color)ColorConverter.ConvertFromString("#FF2A2F33");
                dict["DP_AccentColor"] = (Color)ColorConverter.ConvertFromString("#FF4C8DFF");
                dict["DP_ForegroundColor"] = (Color)ColorConverter.ConvertFromString("#FFEDF2F4");
            }
            else
            {
                dict["PrimaryColor"] = (Color)ColorConverter.ConvertFromString("#FF2D6CDF");
                dict["AccentColor"] = (Color)ColorConverter.ConvertFromString("#FF38B6FF");
                dict["BackgroundColor"] = (Color)ColorConverter.ConvertFromString("#FFF4F6FA");
                dict["PanelColor"] = (Color)ColorConverter.ConvertFromString("#FFFFFFFF");
                dict["HeaderColor"] = (Color)ColorConverter.ConvertFromString("#FF16233A");
                dict["CardBorderColor"] = (Color)ColorConverter.ConvertFromString("#FFE2E8F0");
                dict["MutedColor"] = (Color)ColorConverter.ConvertFromString("#FF6B7280");
                dict["SubtleColor"] = (Color)ColorConverter.ConvertFromString("#FFF1F4F9");
                dict["ScrollThumbColor"] = (Color)ColorConverter.ConvertFromString("#FFCBD5E1");
                dict["ScrollThumbHoverColor"] = (Color)ColorConverter.ConvertFromString("#FF94A3B8");

                dict["DP_BackgroundColor"] = (Color)ColorConverter.ConvertFromString("#FFF5F7FA");
                dict["DP_PanelColor"] = (Color)ColorConverter.ConvertFromString("#FFFFFFFF");
                dict["DP_AccentColor"] = (Color)ColorConverter.ConvertFromString("#FF38B6FF");
                dict["DP_ForegroundColor"] = (Color)ColorConverter.ConvertFromString("#FF23395B");
            }

            UpdateResources(dict);

            // Постоянные цвета интерфейса
            Set("SidebarBrush", "#FF0E1626");
            Set("SidebarActiveBrush", "#FF1C2A44");
            Set("SidebarTextBrush", "#FFE8EEF9");
            Set("SidebarMutedBrush", "#FF8FA3BF");
            Set("SuccessBrush", "#FF0E9F6E");
            Set("WarningBrush", "#FFC27803");
            Set("DangerBrush", "#FFDC2626");
            Set("SoftDangerBrush", "#FFFEF2F2");
            Set("SoftSuccessBrush", "#FFECFDF5");
            Set("SoftWarningBrush", "#FFFFF7ED");

            try
            {
                var paletteHelper = new PaletteHelper();
                var mdTheme = paletteHelper.GetTheme();
                mdTheme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);
                paletteHelper.SetTheme(mdTheme);
            }
            catch
            {
                // MaterialDesign может быть ещё не загружен — не критично.
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            try
            {
                ApplyTheme(LoadTheme());
            }
            catch
            {
                // ignore
            }
        }
    }
}
