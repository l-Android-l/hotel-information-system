using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Гостиница
{
    public partial class BookingWindow : Window
    {
        private readonly ТестEntities db;
        private readonly BookingRow existing;
        private readonly List<Комнаты> rooms;

        public bool Saved { get; private set; }
        public int BookingId { get; private set; }

        public BookingWindow(ТестEntities db, BookingRow booking = null)
        {
            InitializeComponent();
            this.db = db;
            this.existing = booking;

            // Перед подбором номера закрываем просроченные проживания, чтобы занятые номера были свободны.
            HotelData.CloseExpiredStays(db);

            var guests = HotelData.GetGuests(db, "");
            GuestBox.ItemsSource = guests;

            rooms = db.Комнаты.Include("СтатусыКомнат").ToList();
            var options = rooms
                .Where(r =>
                {
                    string status = r.СтатусыКомнат != null ? r.СтатусыКомнат.Наименование : "";
                    // Занятые и ремонтируемые номера недоступны для новых броней;
                    // для редактируемой брони её собственный номер остаётся в списке.
                    if (status == "Ремонт" || status == "Занят")
                        return existing != null && existing.RoomId == r.Id;
                    return true;
                })
                .Select(r => new RoomOption
                {
                    Id = r.Id,
                    Capacity = r.Capacity,
                    Title = r.RoomNumber + " · " + (r.СтатусыКомнат != null ? r.СтатусыКомнат.Наименование : "—")
                          + " · " + (r.PricePerNight ?? 0).ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + " ₽/ночь"
                })
                .ToList();
            RoomBox.ItemsSource = options;

            if (existing != null)
            {
                Title = "Редактирование брони";
                TitleText.Text = "Бронь №" + existing.Id;
                SubtitleText.Text = "Изменения дат проверяются на пересечение с другими бронями";
                GuestBox.SelectedItem = guests.FirstOrDefault(g => g.Id == existing.GuestId);
                RoomBox.SelectedItem = options.FirstOrDefault(o => o.Id == existing.RoomId);
                CheckInPicker.SelectedDate = existing.CheckIn;
                CheckOutPicker.SelectedDate = existing.CheckOut;
                GuestsBox.Text = existing.GuestsCount.ToString();
                NotesBox.Text = existing.Notes ?? "";
            }
            else
            {
                if (guests.Count > 0) GuestBox.SelectedIndex = 0;
                CheckInPicker.SelectedDate = DateTime.Today;
                CheckOutPicker.SelectedDate = DateTime.Today.AddDays(1);
                GuestsBox.Text = "1";
            }

            UpdatePrice();
        }

        private RoomOption SelectedRoom { get { return RoomBox.SelectedItem as RoomOption; } }
        private GuestRow SelectedGuest { get { return GuestBox.SelectedItem as GuestRow; } }

        private void RoomBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdatePrice();
        }

        private void Dates_Changed(object sender, SelectionChangedEventArgs e)
        {
            UpdatePrice();
        }

        private void UpdatePrice()
        {
            if (PriceText == null) return;
            var room = SelectedRoom;
            DateTime? from = CheckInPicker.SelectedDate;
            DateTime? to = CheckOutPicker.SelectedDate;
            if (room == null || !from.HasValue || !to.HasValue || to.Value <= from.Value)
            {
                PriceText.Text = "—";
                return;
            }
            int nights = (int)(to.Value.Date - from.Value.Date).TotalDays;
            var entity = rooms.FirstOrDefault(r => r.Id == room.Id);
            decimal price = entity != null ? (entity.PricePerNight ?? 0) : 0;
            PriceText.Text = (nights * price).ToString("N0", CultureInfo.GetCultureInfo("ru-RU")) + " ₽  ·  " + nights + " " + NightsWord(nights);
        }

        private static string NightsWord(int n)
        {
            int mod100 = n % 100, mod10 = n % 10;
            if (mod100 >= 11 && mod100 <= 14) return "ночей";
            if (mod10 == 1) return "ночь";
            if (mod10 >= 2 && mod10 <= 4) return "ночи";
            return "ночей";
        }

        private void ShowError(string text)
        {
            ErrorText.Text = text;
            ErrorText.Visibility = Visibility.Visible;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";

            var guest = SelectedGuest;
            var room = SelectedRoom;
            if (guest == null)
            {
                ShowError("Выберите гостя. Если его нет в списке — добавьте гостя в разделе «Гости».");
                return;
            }
            if (room == null)
            {
                ShowError("Выберите номер.");
                return;
            }
            if (!CheckInPicker.SelectedDate.HasValue || !CheckOutPicker.SelectedDate.HasValue)
            {
                ShowError("Укажите даты заезда и выезда.");
                return;
            }

            DateTime checkIn = CheckInPicker.SelectedDate.Value.Date;
            DateTime checkOut = CheckOutPicker.SelectedDate.Value.Date;
            if (checkOut <= checkIn)
            {
                ShowError("Дата выезда должна быть позже даты заезда.");
                return;
            }
            if (existing == null && checkIn < DateTime.Today)
            {
                ShowError("Дата заезда не может быть в прошлом.");
                return;
            }

            // Актуальный статус номера из БД: защита от бронирования занятого или ремонтируемого номера.
            // (Список номеров в окне уже отфильтрован, но статус мог измениться после открытия окна.)
            string roomStatus = db.Database.SqlQuery<string>(
                "SELECT ISNULL(s.Наименование, N'') FROM dbo.Комнаты r LEFT JOIN dbo.СтатусыКомнат s ON s.Id = r.StatusId WHERE r.Id = @p0",
                room.Id).FirstOrDefault() ?? "";
            bool sameRoomBooking = existing != null && existing.RoomId == room.Id;
            if (roomStatus == "Ремонт" && !sameRoomBooking)
            {
                ShowError("Номер находится в ремонте и недоступен для бронирования.");
                return;
            }
            if (roomStatus == "Занят" && !sameRoomBooking)
            {
                ShowError("Номер сейчас занят гостем. Выберите другой номер или дождитесь выезда.");
                return;
            }

            int guestsCount;
            if (!int.TryParse((GuestsBox.Text ?? "").Trim(), out guestsCount) || guestsCount < 1)
            {
                ShowError("Количество гостей — целое число больше нуля.");
                return;
            }
            if (room.Capacity.HasValue && room.Capacity.Value > 0 && guestsCount > room.Capacity.Value)
            {
                ShowError("В номере " + room.Title.Split('·')[0].Trim() + " помещается не больше " + room.Capacity.Value + " чел.");
                return;
            }

            try
            {
                int excludeId = existing != null ? existing.Id : 0;
                if (HotelData.RoomHasConflict(db, room.Id, checkIn, checkOut, excludeId))
                {
                    ShowError("На эти даты номер уже занят или забронирован. Выберите другие даты или другой номер.");
                    return;
                }

                string notes = (NotesBox.Text ?? "").Trim();
                string roomNumber = room.Title.Split('·')[0].Trim();

                if (existing == null)
                {
                    BookingId = db.Database.SqlQuery<int>(@"
INSERT INTO dbo.Брони (GuestId, RoomId, CheckInDate, CheckOutDate, Status, GuestsCount, Notes, CreatedBy)
VALUES (@p0, @p1, @p2, @p3, N'booked', @p4, @p5, @p6);
SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        guest.Id, room.Id, checkIn, checkOut, guestsCount, Null(notes), db.CurrentUserId).First();

                    AuditWriter.Write(db, "Брони", BookingId.ToString(), "INSERT", db.AuditUser,
                        "Бронь: " + guest.FullName + " → №" + roomNumber + ", " + HotelData.FormatDate(checkIn) + "–" + HotelData.FormatDate(checkOut));
                }
                else
                {
                    BookingId = existing.Id;
                    db.Database.ExecuteSqlCommand(@"
UPDATE dbo.Брони
SET GuestId = @p0, RoomId = @p1, CheckInDate = @p2, CheckOutDate = @p3, GuestsCount = @p4, Notes = @p5
WHERE Id = @p6",
                        guest.Id, room.Id, checkIn, checkOut, guestsCount, Null(notes), existing.Id);

                    AuditWriter.Write(db, "Брони", existing.Id.ToString(), "UPDATE", db.AuditUser,
                        "Бронь: " + guest.FullName + " → №" + roomNumber + ", " + HotelData.FormatDate(checkIn) + "–" + HotelData.FormatDate(checkOut));
                }

                // Если бронь начинается сегодня, номер помечается как забронированный.
                if (checkIn <= DateTime.Today && (existing == null || existing.Status == "booked"))
                {
                    db.Database.ExecuteSqlCommand(
                        "UPDATE dbo.Комнаты SET StatusId = 5 WHERE Id = @p0 AND StatusId IN (1, 5)", room.Id);
                }

                // Перенос брони в другой номер: возвращаем прежнему номеру корректный статус.
                if (existing != null && existing.RoomId != room.Id)
                {
                    HotelData.RefreshRoomStatus(db, existing.RoomId);
                    if (existing.Status == "active")
                    {
                        db.Database.ExecuteSqlCommand(
                            "UPDATE dbo.Комнаты SET StatusId = 2 WHERE Id = @p0 AND StatusId IN (1, 3, 5)", room.Id);
                    }
                }

                Saved = true;
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить бронь: " + ex.Message);
            }
        }

        private static object Null(string value)
        {
            return string.IsNullOrEmpty(value) ? (object)DBNull.Value : value;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
