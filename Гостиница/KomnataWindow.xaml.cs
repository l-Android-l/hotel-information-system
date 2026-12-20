using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Гостиница
{
    public partial class KomnataWindow : Window
    {
        private readonly ТестEntities db;
        private Комнаты room;
        private readonly Service main;

        public KomnataWindow(Service mainWindow, ТестEntities context, Комнаты existing = null)
        {
            InitializeComponent();
            db = context;
            main = mainWindow;
            room = existing;

            var statuses = db.СтатусыКомнат.Select(s => new { s.Id, s.Наименование }).ToList();
            StatusBox.ItemsSource = statuses;
            StatusBox.DisplayMemberPath = "Наименование";
            StatusBox.SelectedValuePath = "Id";

            if (room != null)
            {
                Title = "Номер №" + room.RoomNumber;
                TitleText.Text = "Номер №" + room.RoomNumber;
                SubtitleText.Text = "Редактирование параметров номера";
                RoomNumberBox.Text = room.RoomNumber;
                FloorBox.Text = room.Floor.ToString();
                CapacityBox.Text = room.Capacity?.ToString() ?? "2";
                StatusBox.SelectedValue = room.StatusId;
                PriceBox.Text = (room.PricePerNight ?? 0).ToString("0", CultureInfo.InvariantCulture);
                DescriptionBox.Text = room.Description;
            }
            else
            {
                FloorBox.Text = "1";
                CapacityBox.Text = "2";
                PriceBox.Text = "3500";
                if (StatusBox.Items.Count > 0) StatusBox.SelectedValue = 1;
            }
        }

        private void ShowError(string text)
        {
            ErrorText.Text = text;
            ErrorText.Visibility = Visibility.Visible;
        }

        private void Step(TextBox box, int delta, int min, int max)
        {
            int v;
            if (!int.TryParse(box.Text, out v)) v = min;
            v = Math.Max(min, Math.Min(max, v + delta));
            box.Text = v.ToString();
        }

        private void FloorInc_Click(object sender, RoutedEventArgs e) { Step(FloorBox, 1, 1, 99); }
        private void FloorDec_Click(object sender, RoutedEventArgs e) { Step(FloorBox, -1, 1, 99); }
        private void CapInc_Click(object sender, RoutedEventArgs e) { Step(CapacityBox, 1, 1, 50); }
        private void CapDec_Click(object sender, RoutedEventArgs e) { Step(CapacityBox, -1, 1, 50); }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;
            string number = (RoomNumberBox.Text ?? "").Trim();
            if (number.Length == 0) { ShowError("Укажите номер комнаты."); RoomNumberBox.Focus(); return; }
            if (number.Length > 10) { ShowError("Номер комнаты — не длиннее 10 символов."); RoomNumberBox.Focus(); return; }

            int floor;
            if (!int.TryParse((FloorBox.Text ?? "").Trim(), out floor) || floor < 1 || floor > 99)
            {
                ShowError("Этаж — целое число от 1 до 99.");
                FloorBox.Focus();
                return;
            }

            int capacity;
            if (!int.TryParse((CapacityBox.Text ?? "").Trim(), out capacity) || capacity < 1 || capacity > 50)
            {
                ShowError("Вместимость — целое число от 1 до 50 человек.");
                CapacityBox.Focus();
                return;
            }

            decimal price;
            string priceText = (PriceBox.Text ?? "").Trim().Replace(" ", "").Replace(",", ".");
            if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price) || price < 0 || price > 1000000)
            {
                ShowError("Цена за ночь — число от 0 до 1 000 000 ₽ (например, 4500).");
                PriceBox.Focus();
                return;
            }

            if (StatusBox.SelectedValue == null)
            {
                ShowError("Выберите статус номера.");
                return;
            }

            try
            {
                int excludeId = room != null ? room.Id : 0;
                int duplicate = db.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.Комнаты WHERE RoomNumber = @p0 AND Id <> @p1", number, excludeId).FirstOrDefault();
                if (duplicate > 0)
                {
                    ShowError("Номер «" + number + "» уже есть в системе. Номера не могут повторяться.");
                    RoomNumberBox.Focus();
                    return;
                }

                if (room == null)
                {
                    room = new Комнаты();
                    db.Комнаты.Add(room);
                }

                room.RoomNumber = number;
                room.Floor = floor;
                room.StatusId = (int)StatusBox.SelectedValue;
                room.Capacity = capacity;
                room.PricePerNight = price;
                room.Description = (DescriptionBox.Text ?? "").Trim();

                db.SaveChanges();
                if (main != null) main.LoadData();
                Close();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить номер: " + ex.Message);
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
