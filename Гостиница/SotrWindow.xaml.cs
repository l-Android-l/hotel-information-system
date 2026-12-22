using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace Гостиница
{
    public partial class SotrWindow : Window
    {
        private ТестEntities db;
        private Сотрудники sot;
        private Service main;
        private byte[] photo;

        public SotrWindow(Service mainWindow, ТестEntities context, Сотрудники existing = null)
        {
            InitializeComponent();
            db = context;
            main = mainWindow;
            sot = existing;

            var positions = db.Должности.Select(d => new { d.Id, d.Наименование }).ToList();
            PositionBox.ItemsSource = positions;
            PositionBox.DisplayMemberPath = "Наименование";
            PositionBox.SelectedValuePath = "Id";

            if (sot != null)
            {
                TitleText.Text = "Редактирование сотрудника";
                SubtitleText.Text = "Оставьте пароль пустым, чтобы не менять его";
                Title = "Сотрудник — редактирование";
                FioBox.Text = sot.ФИО;
                PositionBox.SelectedValue = sot.PositionId;
                LoginBox.Text = sot.Login;
                HireDateBox.SelectedDate = sot.HireDate;
                photo = sot.Фото;
            }
            else
            {
                TitleText.Text = "Новый сотрудник";
                SubtitleText.Text = "Логин и пароль для входа в систему";
                Title = "Сотрудник — добавление";
            }
            UpdateAvatarPreview();
        }

        private static string Initials(string fio)
        {
            if (string.IsNullOrWhiteSpace(fio)) return "?";
            var parts = fio.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string result = "";
            for (int i = 0; i < parts.Length && i < 2; i++)
                result += char.ToUpper(parts[i][0]);
            return result;
        }

        /// <summary>Показывает фото в круглом превью или инициалы, если фото нет.</summary>
        private void UpdateAvatarPreview()
        {
            if (AvatarPreview == null) return;
            var brush = AvatarBrushConverter.ToBrush(photo, 128);
            if (brush != null)
            {
                AvatarPreview.Background = brush;
                AvatarInitials.Visibility = Visibility.Collapsed;
                RemovePhotoButton.Visibility = Visibility.Visible;
            }
            else
            {
                AvatarPreview.Background = new SolidColorBrush(Color.FromRgb(0x24, 0x38, 0x5A));
                bool empty = string.IsNullOrWhiteSpace(FioBox.Text);
                AvatarInitials.Text = empty ? "\uE77B" : Initials(FioBox.Text);
                AvatarInitials.FontFamily = new FontFamily(empty ? "Segoe MDL2 Assets" : "Segoe UI");
                AvatarInitials.FontSize = empty ? 20 : 18;
                AvatarInitials.Visibility = Visibility.Visible;
                RemovePhotoButton.Visibility = Visibility.Collapsed;
            }
        }

        private void FioBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            if (photo == null) UpdateAvatarPreview();
        }

        /// <summary>Обрезает изображение по центру до квадрата 256×256 и сохраняет в PNG.</summary>
        private static byte[] NormalizeAvatar(string path)
        {
            using (var src = System.Drawing.Image.FromFile(path))
            {
                int side = Math.Min(src.Width, src.Height);
                if (side <= 0) return null;
                int sx = (src.Width - side) / 2;
                int sy = (src.Height - side) / 2;
                using (var bmp = new System.Drawing.Bitmap(256, 256, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                {
                    using (var g = System.Drawing.Graphics.FromImage(bmp))
                    {
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
                        g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                        g.Clear(System.Drawing.Color.Transparent);
                        g.DrawImage(src, new System.Drawing.Rectangle(0, 0, 256, 256),
                            new System.Drawing.Rectangle(sx, sy, side, side), System.Drawing.GraphicsUnit.Pixel);
                    }
                    using (var ms = new MemoryStream())
                    {
                        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                        return ms.ToArray();
                    }
                }
            }
        }

        private void PickPhoto_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Фото сотрудника",
                Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|Все файлы (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                var info = new FileInfo(dlg.FileName);
                if (info.Length > 8 * 1024 * 1024)
                {
                    ShowError("Файл слишком большой — выберите изображение до 8 МБ.");
                    return;
                }
                byte[] normalized = NormalizeAvatar(dlg.FileName);
                if (normalized == null || normalized.Length == 0)
                {
                    ShowError("Не удалось прочитать изображение. Выберите PNG, JPG или BMP.");
                    return;
                }
                photo = normalized;
                ErrorText.Text = "";
                UpdateAvatarPreview();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось загрузить фото: " + ex.Message);
            }
        }

        private void RemovePhoto_Click(object sender, RoutedEventArgs e)
        {
            photo = null;
            ErrorText.Text = "";
            UpdateAvatarPreview();
        }

        private void ShowError(string msg)
        {
            ErrorText.Text = msg;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            if (string.IsNullOrWhiteSpace(FioBox.Text)) { ShowError("Введите ФИО"); return; }
            if (string.IsNullOrWhiteSpace(LoginBox.Text)) { ShowError("Введите логин"); return; }
            if (sot == null && string.IsNullOrEmpty(PassBox.Password)) { ShowError("Введите пароль для нового сотрудника"); return; }

            try
            {
                if (sot == null)
                {
                    sot = new Сотрудники();
                    db.Сотрудники.Add(sot);
                }

                sot.ФИО = FioBox.Text.Trim();
                sot.PositionId = PositionBox.SelectedValue != null ? (int?)PositionBox.SelectedValue : null;
                sot.Login = LoginBox.Text.Trim();
                if (!string.IsNullOrEmpty(PassBox.Password)) sot.PasswordHash = PasswordHasher.Hash(PassBox.Password);
                sot.HireDate = HireDateBox.SelectedDate ?? DateTime.Now;
                sot.Фото = photo;

                db.SaveChanges();
                if (main != null) main.LoadData();
                this.Close();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить: " + ex.Message);
            }
        }
    }
}
