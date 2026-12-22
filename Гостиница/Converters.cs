using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Гостиница
{
    /// <summary>Аватар сотрудника (byte[]) в круглую картинку; null — показываются инициалы.</summary>
    public class AvatarBrushConverter : IValueConverter
    {
        public static ImageBrush ToBrush(byte[] bytes, int decodeWidth = 128)
        {
            if (bytes == null || bytes.Length == 0) return null;
            try
            {
                using (var ms = new MemoryStream(bytes))
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.DecodePixelWidth = decodeWidth;
                    bmp.StreamSource = ms;
                    bmp.EndInit();
                    bmp.Freeze();
                    var brush = new ImageBrush(bmp) { Stretch = Stretch.UniformToFill };
                    brush.Freeze();
                    return brush;
                }
            }
            catch
            {
                return null;
            }
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return ToBrush(value as byte[]);
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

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
