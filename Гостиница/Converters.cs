using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Гостиница
{
    /// <summary>Цвет бейджа по текстовому статусу/состоянию.</summary>
    public class StatusToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string text = (value ?? "").ToString().ToLowerInvariant();
            string color;
            if (text.Contains("свобод")) color = "#0E9F6E";
            else if (text.Contains("занят") || text.Contains("прожив")) color = "#2D6CDF";
            else if (text.Contains("убран") || text.Contains("забронир")) color = "#7C3AED";
            else if (text.Contains("ремонт") || text.Contains("сломан") || text.Contains("отмен")) color = "#DC2626";
            else if (text.Contains("новое")) color = "#0E7490";
            else if (text.Contains("хорош")) color = "#0E9F6E";
            else color = "#6B7280";
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
