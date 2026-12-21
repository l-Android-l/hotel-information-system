using System.Windows;

namespace Гостиница
{
    /// <summary>
    /// Присоединённые свойства для пунктов бокового меню: иконка (глиф Segoe MDL2 Assets)
    /// и признак свёрнутого режима (скрывает текстовую подпись).
    /// </summary>
    public static class Nav
    {
        public static readonly DependencyProperty IconProperty =
            DependencyProperty.RegisterAttached("Icon", typeof(string), typeof(Nav), new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty CollapsedProperty =
            DependencyProperty.RegisterAttached("Collapsed", typeof(bool), typeof(Nav), new PropertyMetadata(false));

        public static string GetIcon(DependencyObject obj) { return (string)obj.GetValue(IconProperty); }
        public static void SetIcon(DependencyObject obj, string value) { obj.SetValue(IconProperty, value); }

        public static bool GetCollapsed(DependencyObject obj) { return (bool)obj.GetValue(CollapsedProperty); }
        public static void SetCollapsed(DependencyObject obj, bool value) { obj.SetValue(CollapsedProperty, value); }
    }
}
