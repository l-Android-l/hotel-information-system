using MaterialDesignThemes.Wpf;
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Гостиница
{
    public partial class App : Application
    {
        private const string ThemeKey = "AppTheme";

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

        public static void UpdateResources(Dictionary<string, Color> dict)
        {
            // Прямое присвоение через индексатор гарантирует обновление DynamicResource
            Application.Current.Resources["PrimaryBrush"] = new SolidColorBrush(dict["PrimaryColor"]);
            Application.Current.Resources["BackgroundBrush"] = new SolidColorBrush(dict["BackgroundColor"]);
            Application.Current.Resources["PanelBrush"] = new SolidColorBrush(dict["PanelColor"]);
            Application.Current.Resources["HeaderBrush"] = new SolidColorBrush(dict["HeaderColor"]);

            // Безопасное обновление DatePicker (без лишних проверок)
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
                dict["PrimaryColor"] = (Color)ColorConverter.ConvertFromString("#FF2D6CDF");
                dict["AccentColor"] = (Color)ColorConverter.ConvertFromString("#FF38B6FF");
                dict["BackgroundColor"] = (Color)ColorConverter.ConvertFromString("#FF1E1E24");
                dict["PanelColor"] = (Color)ColorConverter.ConvertFromString("#FF2D2D34");
                dict["HeaderColor"] = (Color)ColorConverter.ConvertFromString("#FFFFFFFF");

                dict["DP_BackgroundColor"] = (Color)ColorConverter.ConvertFromString("#FF1F2326");
                dict["DP_PanelColor"] = (Color)ColorConverter.ConvertFromString("#FF2A2F33");
                dict["DP_AccentColor"] = (Color)ColorConverter.ConvertFromString("#FF2D6CDF");
                dict["DP_ForegroundColor"] = (Color)ColorConverter.ConvertFromString("#FFEDF2F4");
            }
            else
            {
                dict["PrimaryColor"] = (Color)ColorConverter.ConvertFromString("#FF2D6CDF");
                dict["AccentColor"] = (Color)ColorConverter.ConvertFromString("#FF38B6FF");
                dict["BackgroundColor"] = (Color)ColorConverter.ConvertFromString("#FFF5F7FA");
                dict["PanelColor"] = (Color)ColorConverter.ConvertFromString("#FFFFFFFF");
                dict["HeaderColor"] = (Color)ColorConverter.ConvertFromString("#FF23395B");

                dict["DP_BackgroundColor"] = (Color)ColorConverter.ConvertFromString("#FFF5F7FA");
                dict["DP_PanelColor"] = (Color)ColorConverter.ConvertFromString("#FFFFFFFF");
                dict["DP_AccentColor"] = (Color)ColorConverter.ConvertFromString("#FF38B6FF");
                dict["DP_ForegroundColor"] = (Color)ColorConverter.ConvertFromString("#FF23395B");
            }

            // 1. Обновляем кастомные кисти
            UpdateResources(dict);

            // 2. Официальный и надежный способ переключения MaterialDesign темы
            try
            {
                var paletteHelper = new PaletteHelper();
                var mdTheme = paletteHelper.GetTheme();
                mdTheme.SetBaseTheme(isDark ? BaseTheme.Dark : BaseTheme.Light);
                paletteHelper.SetTheme(mdTheme);
            }
            catch
            {
                // Игнорируем, если MaterialDesign словари еще не загрузились в App.xaml
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            try
            {
                var theme = LoadTheme();
                ApplyTheme(theme);
            }
            catch
            {
                // ignore
            }
        }
    }
}