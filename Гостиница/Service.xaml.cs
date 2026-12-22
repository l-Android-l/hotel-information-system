using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Гостиница
{
    /// <summary>
    /// Главное окно: боковое меню, сводка, брони, гости, номера, обслуживание,
    /// склад, сотрудники, справочники, отчёты, журнал и настройки.
    /// </summary>
    public partial class Service : Window
    {
        public ТестEntities db = new ТестEntities();
        public string CurrentRefSelection { get; set; }

        private bool loaded;
        private bool suppressFilterEvents;
        private Сотрудники currentUser;
        private AppRole role = AppRole.Unknown;
        private string currentPage = "dashboard";
        private string hotelName = "Гостиница";

        private List<Обслуживание> all = new List<Обслуживание>();
        private List<Комнаты> KOM = new List<Комнаты>();
        private List<Склад> SKL = new List<Склад>();
        private List<Сотрудники> SOT = new List<Сотрудники>();

        private List<BookingRow> bookingRows = new List<BookingRow>();
        private List<GuestRow> guestRows = new List<GuestRow>();
        private List<RoomReportRow> reportRows = new List<RoomReportRow>();
        private ReportSummary reportSummary;
        private DispatcherTimer toastTimer;
        private bool sidebarCollapsed;
        private bool hasMainNav = true, hasAnalyticsNav = true, hasSystemNav = true;

        public Service()
        {
            InitializeComponent();
            db = new ТестEntities();

            App.ApplyTheme(App.LoadTheme());
            UpdateThemeLabels();

            BookingsGrid.MouseDoubleClick += BookingsGrid_MouseDoubleClick;
            GuestsGrid.MouseDoubleClick += GuestsGrid_MouseDoubleClick;

            ReportFrom.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            ReportTo.SelectedDate = DateTime.Today;

            this.Loaded += Service_Loaded;
        }

        private void Service_Loaded(object sender, RoutedEventArgs e)
        {
            currentUser = this.Tag as Сотрудники;
            if (currentUser != null)
            {
                db.AuditUser = currentUser.ФИО;
                db.CurrentUserId = currentUser.Id;
                role = Access.Parse(ReadRoleCode(currentUser.PositionId));
            }
            else
            {
                role = AppRole.Unknown;
            }

            UpdateSidebarUser();
            ApplyAccess();
            TodayText.Text = Capitalize(DateTime.Now.ToString("dddd, d MMMM", CultureInfo.GetCultureInfo("ru-RU")));
            AboutText.Text = "ИС «Гостиница» · версия 2.0.3 · WPF, Entity Framework 6, MS SQL Server";
            loaded = true;

            LoadData();
            ShowPage("dashboard");
        }

        private static string Capitalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return char.ToUpper(text[0]) + text.Substring(1);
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

        /// <summary>Имя, роль, инициалы и аватар текущего пользователя в футере сайдбара.</summary>
        private void UpdateSidebarUser()
        {
            if (currentUser == null)
            {
                UserNameTextBlock.Text = "";
                UserRoleText.Text = Access.Title(role);
                UserInitialsText.Text = "?";
                UserAvatar.Background = new SolidColorBrush(Color.FromRgb(0x24, 0x38, 0x5A));
                UserInitialsText.Visibility = Visibility.Visible;
                return;
            }
            UserNameTextBlock.Text = currentUser.ФИО ?? "";
            UserRoleText.Text = Access.Title(role);
            UserInitialsText.Text = Initials(currentUser.ФИО);
            var brush = AvatarBrushConverter.ToBrush(currentUser.Фото, 96);
            if (brush != null)
            {
                UserAvatar.Background = brush;
                UserInitialsText.Visibility = Visibility.Collapsed;
            }
            else
            {
                UserAvatar.Background = new SolidColorBrush(Color.FromRgb(0x24, 0x38, 0x5A));
                UserInitialsText.Visibility = Visibility.Visible;
            }
        }

        private string ReadRoleCode(int? positionId)
        {
            try
            {
                if (!positionId.HasValue) return "";
                return db.Database.SqlQuery<string>(
                    "SELECT ISNULL(RoleCode, N'') FROM dbo.Должности WHERE Id = @p0", positionId.Value).FirstOrDefault() ?? "";
            }
            catch
            {
                return "";
            }
        }

        // ==================== ДОСТУП ====================

        private Dictionary<string, RadioButton> NavButtons()
        {
            return new Dictionary<string, RadioButton>
            {
                { "dashboard", NavDashboard }, { "bookings", NavBookings }, { "guests", NavGuests },
                { "rooms", NavRooms }, { "service", NavService }, { "stock", NavStock },
                { "staff", NavStaff }, { "refs", NavRefs }, { "reports", NavReports },
                { "audit", NavAudit }, { "settings", NavSettings }
            };
        }

        private Dictionary<string, Grid> Pages()
        {
            return new Dictionary<string, Grid>
            {
                { "dashboard", PageDashboard }, { "bookings", PageBookings }, { "guests", PageGuests },
                { "rooms", PageRooms }, { "service", PageService }, { "stock", PageStock },
                { "staff", PageStaff }, { "refs", PageRefs }, { "reports", PageReports },
                { "audit", PageAudit }, { "settings", PageSettings }
            };
        }

        private void ApplyAccess()
        {
            bool main = false, analytics = false, system = false;
            foreach (var pair in NavButtons())
            {
                bool visible = Access.CanSee(role, pair.Key);
                pair.Value.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
                if (!visible) continue;
                if (pair.Key == "reports" || pair.Key == "audit") analytics = true;
                else if (pair.Key == "settings") system = true;
                else main = true;
            }
            hasMainNav = main;
            hasAnalyticsNav = analytics;
            hasSystemNav = system;
            UpdateNavHeaders();
        }

        /// <summary>Заголовки групп скрываются, если все пункты группы недоступны роли (и в свёрнутом меню).</summary>
        private void UpdateNavHeaders()
        {
            NavGroupMain.Visibility = (!sidebarCollapsed && hasMainNav) ? Visibility.Visible : Visibility.Collapsed;
            NavGroupAnalytics.Visibility = (!sidebarCollapsed && hasAnalyticsNav) ? Visibility.Visible : Visibility.Collapsed;
            NavGroupSystem.Visibility = (!sidebarCollapsed && hasSystemNav) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
        {
            SetSidebarCollapsed(!sidebarCollapsed);
        }

        /// <summary>Сворачивает боковое меню до полосы с одними иконками или разворачивает обратно.</summary>
        private void SetSidebarCollapsed(bool collapsed)
        {
            sidebarCollapsed = collapsed;
            SidebarColumn.Width = new GridLength(collapsed ? 68 : 228);
            BrandExpanded.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            BrandCollapsed.Visibility = collapsed ? Visibility.Visible : Visibility.Collapsed;
            UserInfoPanel.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
            UserAvatarColumn.Width = collapsed ? new GridLength(1, GridUnitType.Star) : new GridLength(34);
            UserInfoColumn.Width = collapsed ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
            SidebarFooter.Margin = collapsed ? new Thickness(10, 12, 10, 10) : new Thickness(14, 12, 14, 10);
            SidebarFooter.Padding = collapsed ? new Thickness(0, 10, 0, 10) : new Thickness(8, 12, 8, 8);
            foreach (var pair in NavButtons()) Nav.SetCollapsed(pair.Value, collapsed);
            UpdateNavHeaders();
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (!loaded) return;
            var rb = sender as RadioButton;
            if (rb == null) return;
            string key = rb.Tag as string;
            if (!string.IsNullOrEmpty(key)) ShowPage(key);
        }

        private void ShowPage(string key)
        {
            if (!Access.CanSee(role, key)) key = "dashboard";

            var pages = Pages();
            foreach (var pair in pages)
                pair.Value.Visibility = pair.Key == key ? Visibility.Visible : Visibility.Collapsed;

            currentPage = key;
            var nav = NavButtons();
            if (nav.ContainsKey(key) && nav[key].IsChecked != true)
                nav[key].IsChecked = true;

            string title, subtitle;
            switch (key)
            {
                case "dashboard": title = "Сводка"; subtitle = "Ключевые показатели на " + HotelData.FormatDate(DateTime.Today); break;
                case "bookings": title = "Брони"; subtitle = "Бронирование, заезд и выезд гостей"; break;
                case "guests": title = "Гости"; subtitle = "Картотека гостей и контактные данные"; break;
                case "rooms": title = "Номера"; subtitle = "Номерной фонд, статусы и стоимость ночи"; break;
                case "service": title = "Обслуживание"; subtitle = "Заявки на уборку, ремонт и техническое обслуживание"; break;
                case "stock": title = "Склад"; subtitle = "Имущество, расходники и состояние позиций"; break;
                case "staff": title = "Сотрудники"; subtitle = "Штат и учётные записи"; break;
                case "refs": title = "Справочники"; subtitle = "Типы обслуживания, должности, статусы и состояния"; break;
                case "reports": title = "Отчёты"; subtitle = "Загрузка номерного фонда и выручка за период"; break;
                case "audit": title = "Журнал действий"; subtitle = "Кто, что и когда изменил в системе"; break;
                case "settings": title = "Настройки"; subtitle = "Реквизиты отеля, резервные копии и оформление"; break;
                default: title = "Гостиница"; subtitle = ""; break;
            }
            PageTitle.Text = title;
            PageSubtitle.Text = subtitle;
            Title = "Гостиница — " + title.ToLower();

            ApplyEditPermissions(key);
            RefreshPage(key);
        }

        private void ApplyEditPermissions(string key)
        {
            bool admin = role == AppRole.Admin;
            bool canEdit = Access.CanEdit(role, key);
            bool canEditStaff = admin;
            bool canEditRefs = admin;

            SetVisible(AddBookingButton, canEdit);
            SetVisible(CheckInButton, canEdit);
            SetVisible(CheckOutButton, canEdit);
            SetVisible(CancelBookingButton, canEdit);

            SetVisible(AddGuestButton, canEdit);
            SetVisible(EditGuestButton, canEdit);
            SetVisible(DeleteGuestButton, canEdit);

            SetVisible(AddKomButton, admin);
            SetVisible(EditKomButton, admin);
            SetVisible(DeleteKomButton, admin);

            SetVisible(AddButton, canEdit);
            SetVisible(EditButton, canEdit);
            SetVisible(DeleteButton, canEdit);

            SetVisible(AddSklButton, canEdit);
            SetVisible(EditSklButton, canEdit);
            SetVisible(DeleteSklButton, canEdit);

            SetVisible(AddSotButton, canEditStaff);
            SetVisible(EditSotButton, canEditStaff);
            SetVisible(DeleteSotButton, canEditStaff);

            SetVisible(AddRefButton, canEditRefs);
            SetVisible(EditRefButton, canEditRefs);
            SetVisible(DeleteRefButton, canEditRefs);
        }

        private static void SetVisible(UIElement element, bool visible)
        {
            if (element != null) element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        private void RefreshPage(string key)
        {
            switch (key)
            {
                case "dashboard": LoadDashboard(); break;
                case "bookings": LoadBookings(); break;
                case "guests": LoadGuests(); break;
                case "rooms": ApplyRoomFilter(); break;
                case "service": ApplyServiceFilter(); break;
                case "stock": ApplyStockFilter(); break;
                case "staff": ApplyStaffFilter(); break;
                case "refs": LoadRefsGrid(); break;
                case "reports": EnsureReport(); break;
                case "audit": LoadAudit(); break;
                case "settings": LoadSettings(); break;
            }
        }

        // ==================== ЗАГРУЗКА ДАННЫХ ====================

        public void LoadData()
        {
            try
            {
                HotelData.CloseExpiredStays(db);
                all = db.Обслуживание.Include("ТипыОбслуживания").Include("Сотрудники").ToList();
                KOM = db.Комнаты.Include("СтатусыКомнат").ToList();
                SKL = db.Склад.Include("Состояния").ToList();
                SOT = db.Сотрудники.Include("Должности").ToList();
                if (currentUser != null)
                {
                    var fresh = SOT.FirstOrDefault(u => u.Id == currentUser.Id);
                    if (fresh != null) currentUser = fresh;
                    UpdateSidebarUser();
                }

                InitFilters();
                LoadGuests();
                LoadBookings();
                LoadDashboard();
                ApplyRoomFilter();
                ApplyStockFilter();
                ApplyStaffFilter();

                if (currentPage == "refs") LoadRefsGrid();
                if (currentPage == "service") ApplyServiceFilter();
                if (currentPage == "dashboard") LoadDashboard();
            }
            catch (Exception ex)
            {
                ShowToast("Ошибка загрузки данных: " + ex.Message, true);
            }
        }

        private void InitFilters()
        {
            suppressFilterEvents = true;
            try
            {
                string serviceSel = ComboBox1.SelectedItem as string;
                ComboBox1.Items.Clear();
                ComboBox1.Items.Add("Все");
                foreach (var name in db.ТипыОбслуживания.Select(t => t.Наименование).Distinct().ToList()) ComboBox1.Items.Add(name);
                SelectOrFirst(ComboBox1, serviceSel);

                string roomSel = ComboBox2.SelectedItem as string;
                ComboBox2.Items.Clear();
                ComboBox2.Items.Add("Все");
                foreach (var name in db.СтатусыКомнат.Select(s => s.Наименование).Distinct().ToList()) ComboBox2.Items.Add(name);
                SelectOrFirst(ComboBox2, roomSel);

                string stockSel = ComboBox3.SelectedItem as string;
                ComboBox3.Items.Clear();
                ComboBox3.Items.Add("Все");
                foreach (var t in db.Склад.Select(s => s.Тип).Where(t => t != null).Distinct().ToList()) ComboBox3.Items.Add(t);
                SelectOrFirst(ComboBox3, stockSel);

                string staffSel = ComboBox4.SelectedItem as string;
                ComboBox4.Items.Clear();
                ComboBox4.Items.Add("Все");
                foreach (var p in db.Должности.Select(d => d.Наименование).Distinct().ToList()) ComboBox4.Items.Add(p);
                SelectOrFirst(ComboBox4, staffSel);

                string bookingSel = FilterBooking.SelectedItem as string;
                FilterBooking.Items.Clear();
                FilterBooking.Items.Add("Все статусы");
                FilterBooking.Items.Add("Забронированы");
                FilterBooking.Items.Add("Проживают");
                FilterBooking.Items.Add("Завершены");
                FilterBooking.Items.Add("Отменены");
                SelectOrFirst(FilterBooking, bookingSel);

                string refSel = null;
                if (!string.IsNullOrEmpty(CurrentRefSelection)) refSel = CurrentRefSelection;
                else if (RefTableBox.SelectedItem != null) refSel = RefTableBox.SelectedItem.ToString();
                RefTableBox.Items.Clear();
                foreach (var it in new[] { "ТипыОбслуживания", "Должности", "СтатусыКомнат", "Состояния" }) RefTableBox.Items.Add(it);
                if (!string.IsNullOrEmpty(refSel) && RefTableBox.Items.Contains(refSel))
                    RefTableBox.SelectedItem = refSel;
                else
                    RefTableBox.SelectedIndex = 0;
            }
            finally
            {
                suppressFilterEvents = false;
            }
        }

        private static void SelectOrFirst(ComboBox box, string value)
        {
            if (!string.IsNullOrEmpty(value) && box.Items.Contains(value)) box.SelectedItem = value;
            else if (box.Items.Count > 0) box.SelectedIndex = 0;
        }

        // ==================== СВОДКА ====================

        private void LoadDashboard()
        {
            try
            {
                int totalRooms = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Комнаты");
                int free = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Комнаты WHERE StatusId = 1");
                int busy = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Комнаты WHERE StatusId = 2");
                int activeBookings = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Брони WHERE Status IN (N'booked', N'active')");
                int serviceWeek = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Обслуживание WHERE ServiceDate >= DATEADD(day, -7, SYSDATETIME())");

                KpiFree.Text = free.ToString();
                KpiFreeHint.Text = "из " + totalRooms + " номеров · готовы к заселению";
                KpiBusy.Text = busy.ToString();
                KpiBusyHint.Text = "загрузка " + (totalRooms > 0 ? Math.Round(100.0 * busy / totalRooms) : 0) + " %";
                KpiBookings.Text = activeBookings.ToString();
                KpiBookingsHint.Text = "проживают и забронированы";
                KpiService.Text = serviceWeek.ToString();
                KpiServiceHint.Text = "обслуживание и уборка за 7 дней";

                RecentGrid.ItemsSource = HotelData.GetRecentService(db, 6);
                FloorList.ItemsSource = HotelData.GetFloorLoad(db);
                AlertsGrid.ItemsSource = HotelData.GetStockAlerts(db);

                var today = DateTime.Today;
                var agenda = HotelData.GetBookings(db, "", "all")
                    .Where(b => (b.Status == "booked" || b.Status == "active") &&
                                (b.CheckIn.Date == today || b.CheckOut.Date == today))
                    .ToList();
                TodayGrid.ItemsSource = agenda;
                bool hasToday = agenda.Count > 0;
                TodayGrid.Visibility = hasToday ? Visibility.Visible : Visibility.Collapsed;
                TodayEmpty.Visibility = hasToday ? Visibility.Collapsed : Visibility.Visible;
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось построить сводку: " + ex.Message, true);
            }
        }

        // ==================== БРОНИ ====================

        private string SelectedBookingStatus()
        {
            switch (FilterBooking.SelectedIndex)
            {
                case 1: return "booked";
                case 2: return "active";
                case 3: return "closed";
                case 4: return "cancelled";
                default: return "all";
            }
        }

        private void LoadBookings()
        {
            try
            {
                bookingRows = HotelData.GetBookings(db, PoiskBooking.Text, SelectedBookingStatus());
                BookingsGrid.ItemsSource = bookingRows;
                int total = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Брони");
                BookingsCountText.Text = "Показано: " + bookingRows.Count + " из " + total;
            }
            catch (Exception ex)
            {
                ShowToast("Ошибка загрузки броней: " + ex.Message, true);
            }
        }

        private BookingRow SelectedBooking()
        {
            return BookingsGrid.SelectedItem as BookingRow;
        }

        private void PoiskBooking_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            LoadBookings();
        }

        private void FilterBooking_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            LoadBookings();
        }

        private void AddBooking_Click(object sender, RoutedEventArgs e)
        {
            var win = new BookingWindow(db) { Owner = this };
            if (win.ShowDialog() == true)
            {
                LoadBookings();
                LoadDashboard();
                ShowToast("Бронь №" + win.BookingId + " создана");
            }
        }

        private void BookingsGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!Access.CanEdit(role, "bookings")) return;
            var booking = SelectedBooking();
            if (booking == null) return;
            var win = new BookingWindow(db, booking) { Owner = this };
            if (win.ShowDialog() == true)
            {
                LoadBookings();
                LoadDashboard();
                ShowToast("Бронь №" + booking.Id + " обновлена");
            }
        }

        private void CheckIn_Click(object sender, RoutedEventArgs e)
        {
            var booking = SelectedBooking();
            if (booking == null) { ShowToast("Выберите бронь в таблице", true); return; }
            if (booking.Status != "booked") { ShowToast("Заехать можно только по забронированной брони", true); return; }
            if (DateTime.Today < booking.CheckIn.Date) { ShowToast("Дата заезда ещё не наступила: " + HotelData.FormatDate(booking.CheckIn), true); return; }
            if (DateTime.Today >= booking.CheckOut.Date) { ShowToast("Срок брони истёк — продлите бронь или отмените её", true); return; }

            try
            {
                db.Database.ExecuteSqlCommand("UPDATE dbo.Брони SET Status = N'active' WHERE Id = @p0 AND Status = N'booked'", booking.Id);
                db.Database.ExecuteSqlCommand("UPDATE dbo.Комнаты SET StatusId = 2 WHERE Id = @p0", booking.RoomId);
                AuditWriter.Write(db, "Брони", booking.Id.ToString(), "UPDATE", db.AuditUser,
                    "Заезд: " + booking.GuestName + " → №" + booking.RoomNumber);
                LoadBookings();
                LoadDashboard();
                ShowToast("Заезд оформлен: " + booking.GuestName + ", номер " + booking.RoomNumber);
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось оформить заезд: " + ex.Message, true);
            }
        }

        private void CheckOut_Click(object sender, RoutedEventArgs e)
        {
            var booking = SelectedBooking();
            if (booking == null) { ShowToast("Выберите бронь в таблице", true); return; }
            if (booking.Status != "active") { ShowToast("Выезд возможен только для проживающего гостя", true); return; }
            if (MessageBox.Show("Оформить выезд гостя " + booking.GuestName + " из номера " + booking.RoomNumber + "?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            try
            {
                db.Database.ExecuteSqlCommand("UPDATE dbo.Брони SET Status = N'closed' WHERE Id = @p0", booking.Id);
                db.Database.ExecuteSqlCommand("UPDATE dbo.Комнаты SET StatusId = 3 WHERE Id = @p0 AND StatusId = 2", booking.RoomId);
                AuditWriter.Write(db, "Брони", booking.Id.ToString(), "UPDATE", db.AuditUser,
                    "Выезд: " + booking.GuestName + ", номер " + booking.RoomNumber);
                LoadBookings();
                LoadDashboard();
                ShowToast("Выезд оформлен. Номер " + booking.RoomNumber + " переведён на уборку");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось оформить выезд: " + ex.Message, true);
            }
        }

        private void CancelBooking_Click(object sender, RoutedEventArgs e)
        {
            var booking = SelectedBooking();
            if (booking == null) { ShowToast("Выберите бронь в таблице", true); return; }
            if (booking.Status != "booked") { ShowToast("Отменить можно только бронь со статусом «Забронирована»", true); return; }
            if (MessageBox.Show("Отменить бронь №" + booking.Id + " (" + booking.GuestName + ")?",
                    "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                db.Database.ExecuteSqlCommand("UPDATE dbo.Брони SET Status = N'cancelled' WHERE Id = @p0", booking.Id);
                db.Database.ExecuteSqlCommand(@"
UPDATE dbo.Комнаты SET StatusId = 1
WHERE Id = @p0 AND StatusId = 5 AND NOT EXISTS (
    SELECT 1 FROM dbo.Брони WHERE RoomId = @p0 AND Status = N'booked' AND CheckInDate <= CAST(GETDATE() AS DATE))",
                    booking.RoomId);
                AuditWriter.Write(db, "Брони", booking.Id.ToString(), "UPDATE", db.AuditUser,
                    "Отмена брони: " + booking.GuestName + ", номер " + booking.RoomNumber);
                LoadBookings();
                LoadDashboard();
                ShowToast("Бронь №" + booking.Id + " отменена");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось отменить бронь: " + ex.Message, true);
            }
        }

        private void ExportBookings_Click(object sender, RoutedEventArgs e)
        {
            var rows = bookingRows.Select(b => new[]
            {
                b.Id.ToString(), b.GuestName, b.GuestPhone ?? "", b.RoomNumber, b.PeriodText,
                b.Nights.ToString(), b.GuestsCount.ToString(), b.StatusText, b.Notes ?? ""
            }).ToList();
            ExportCsv("Брони", new[] { "ID", "Гость", "Телефон", "Номер", "Период", "Ночей", "Гостей", "Статус", "Примечание" }, rows);
        }

        // ==================== ГОСТИ ====================

        private void LoadGuests()
        {
            try
            {
                guestRows = HotelData.GetGuests(db, PoiskGuest.Text);
                GuestsGrid.ItemsSource = guestRows;
                int total = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Гости");
                GuestsCountText.Text = "Показано: " + guestRows.Count + " из " + total + " гостей";
            }
            catch (Exception ex)
            {
                ShowToast("Ошибка загрузки гостей: " + ex.Message, true);
            }
        }

        private GuestRow SelectedGuest()
        {
            return GuestsGrid.SelectedItem as GuestRow;
        }

        private void PoiskGuest_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            LoadGuests();
        }

        private void AddGuest_Click(object sender, RoutedEventArgs e)
        {
            var win = new GuestWindow(db) { Owner = this };
            if (win.ShowDialog() == true)
            {
                LoadGuests();
                LoadDashboard();
                ShowToast("Гость добавлен в картотеку");
            }
        }

        private void EditGuest_Click(object sender, RoutedEventArgs e)
        {
            EditSelectedGuest();
        }

        private void GuestsGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!Access.CanEdit(role, "guests")) return;
            EditSelectedGuest();
        }

        private void EditSelectedGuest()
        {
            var guest = SelectedGuest();
            if (guest == null) { ShowToast("Выберите гостя в таблице", true); return; }
            var win = new GuestWindow(db, guest) { Owner = this };
            if (win.ShowDialog() == true)
            {
                LoadGuests();
                LoadDashboard();
                ShowToast("Данные гостя обновлены");
            }
        }

        private void DeleteGuest_Click(object sender, RoutedEventArgs e)
        {
            var guest = SelectedGuest();
            if (guest == null) { ShowToast("Выберите гостя в таблице", true); return; }
            if (guest.BookingsCount > 0)
            {
                ShowToast("Нельзя удалить гостя: у него есть брони (" + guest.BookingsCount + ")", true);
                return;
            }
            if (MessageBox.Show("Удалить гостя «" + guest.FullName + "»?", "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                db.Database.ExecuteSqlCommand("DELETE FROM dbo.Гости WHERE Id = @p0", guest.Id);
                AuditWriter.Write(db, "Гости", guest.Id.ToString(), "DELETE", db.AuditUser, "Гость: " + guest.FullName);
                LoadGuests();
                LoadDashboard();
                ShowToast("Гость удалён");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось удалить гостя: " + ex.Message, true);
            }
        }

        private void ExportGuests_Click(object sender, RoutedEventArgs e)
        {
            var rows = guestRows.Select(g => new[]
            {
                g.Id.ToString(), g.FullName, g.Phone ?? "", g.Email ?? "", g.Passport ?? "",
                g.BirthDate.HasValue ? HotelData.FormatDate(g.BirthDate.Value) : "", g.BookingsCount.ToString(), g.Notes ?? ""
            }).ToList();
            ExportCsv("Гости", new[] { "ID", "ФИО", "Телефон", "Email", "Паспорт", "Дата рождения", "Броней", "Комментарий" }, rows);
        }

        // ==================== НОМЕРА ====================

        private void ApplyRoomFilter()
        {
            if (Kom == null || KOM == null) return;
            string s = (Poisk2.Text ?? "").ToLower();
            string sel = ComboBox2.SelectedItem as string ?? "Все";
            var filtered = KOM.Where(k =>
                ((k.RoomNumber ?? "").ToLower().Contains(s) ||
                 k.Floor.ToString().Contains(s) ||
                 (k.Description ?? "").ToLower().Contains(s) ||
                 (k.СтатусыКомнат != null && (k.СтатусыКомнат.Наименование ?? "").ToLower().Contains(s)) ||
                 (k.PricePerNight.HasValue && k.PricePerNight.Value.ToString("0").Contains(s)))
                && (sel == "Все" || (k.СтатусыКомнат != null && k.СтатусыКомнат.Наименование == sel))).ToList();
            Kom.ItemsSource = filtered;
            RoomsCountText.Text = "Показано: " + filtered.Count + " из " + KOM.Count + " номеров";
        }

        private void Poisk2_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            ApplyRoomFilter();
        }

        private void ComboBox2_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            ApplyRoomFilter();
        }

        private void AddKom_Click(object sender, RoutedEventArgs e)
        {
            var win = new KomnataWindow(this, db) { Owner = this };
            win.ShowDialog();
            LoadData();
        }

        private void EditKom_Click(object sender, RoutedEventArgs e)
        {
            var selected = Kom.SelectedItem as Комнаты;
            if (selected == null) { ShowToast("Выберите номер в таблице", true); return; }
            var win = new KomnataWindow(this, db, selected) { Owner = this };
            win.ShowDialog();
            LoadData();
        }

        private void DeleteKom_Click(object sender, RoutedEventArgs e)
        {
            var selected = Kom.SelectedItem as Комнаты;
            if (selected == null) { ShowToast("Выберите номер в таблице", true); return; }
            if (MessageBox.Show("Удалить номер " + selected.RoomNumber + "?", "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                db.Комнаты.Remove(selected);
                db.SaveChanges();
                LoadData();
                ShowToast("Номер удалён");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось удалить номер (возможно, есть связанные записи): " + ex.Message, true);
            }
        }

        private void ExportRooms_Click(object sender, RoutedEventArgs e)
        {
            var rows = KOM.Select(r => new[]
            {
                r.RoomNumber, r.Floor.ToString(), r.СтатусыКомнат != null ? r.СтатусыКомнат.Наименование : "",
                r.Capacity.HasValue ? r.Capacity.Value.ToString() : "",
                r.PricePerNight.HasValue ? r.PricePerNight.Value.ToString("0") : "", r.Description ?? ""
            }).ToList();
            ExportCsv("Номера", new[] { "Номер", "Этаж", "Статус", "Вместимость", "Цена за ночь", "Описание" }, rows);
        }

        // ==================== ОБСЛУЖИВАНИЕ ====================

        private void ApplyServiceFilter()
        {
            if (Obsl == null || all == null) return;
            string s = (Poisk1.Text ?? "").ToLower();
            string sel = ComboBox1.SelectedItem as string ?? "Все";
            var filtered = all.Where(o =>
                (o.RoomId.ToString().Contains(s) ||
                 o.EmployeeId.ToString().Contains(s) ||
                 (o.Notes ?? "").ToLower().Contains(s) ||
                 (o.ТипыОбслуживания != null && (o.ТипыОбслуживания.Наименование ?? "").ToLower().Contains(s)) ||
                 (o.Сотрудники != null && (o.Сотрудники.ФИО ?? "").ToLower().Contains(s)) ||
                 o.ServiceDate.ToString("dd.MM.yyyy HH:mm").Contains(s))
                && (sel == "Все" || (o.ТипыОбслуживания != null && o.ТипыОбслуживания.Наименование == sel))).ToList();
            Obsl.ItemsSource = filtered;
            ServiceCountText.Text = "Показано: " + filtered.Count + " из " + all.Count + " заявок";
        }

        private void Poisk_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            ApplyServiceFilter();
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            ApplyServiceFilter();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            var win = new Dob_Obsl(this) { Owner = this };
            win.ShowDialog();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Обслуживание selected = Obsl.SelectedItem as Обслуживание;
            if (selected == null) { ShowToast("Выберите заявку в таблице", true); return; }
            var redact = new Redact_Obsl(selected, this, db) { Owner = this };
            redact.ShowDialog();
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            Обслуживание sel = Obsl.SelectedItem as Обслуживание;
            if (sel == null) { ShowToast("Выберите заявку в таблице", true); return; }
            if (MessageBox.Show("Удалить выбранную заявку на обслуживание?", "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                db.Обслуживание.Remove(sel);
                db.SaveChanges();
                LoadData();
                ShowToast("Заявка удалена");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось удалить заявку: " + ex.Message, true);
            }
        }

        private void ExportService_Click(object sender, RoutedEventArgs e)
        {
            var shown = Obsl.ItemsSource as IEnumerable<Обслуживание> ?? all;
            var rows = shown.Select(o => new[]
            {
                o.Id.ToString(), o.RoomId.ToString(),
                o.ТипыОбслуживания != null ? o.ТипыОбслуживания.Наименование : "",
                o.Сотрудники != null ? o.Сотрудники.ФИО : "",
                o.ServiceDate.ToString("dd.MM.yyyy HH:mm"), o.Notes ?? ""
            }).ToList();
            ExportCsv("Обслуживание", new[] { "ID", "Номер", "Работы", "Сотрудник", "Дата", "Примечание" }, rows);
        }

        // ==================== СКЛАД ====================

        private void ApplyStockFilter()
        {
            if (Skl == null || SKL == null) return;
            string s = (Poisk3.Text ?? "").ToLower();
            string sel = ComboBox3.SelectedItem as string ?? "Все";
            var filtered = SKL.Where(x =>
                ((x.Наименование ?? "").ToLower().Contains(s) ||
                 (x.Тип ?? "").ToLower().Contains(s) ||
                 (x.Состояния != null && (x.Состояния.Наименование ?? "").ToLower().Contains(s)))
                && (sel == "Все" || (x.Тип != null && x.Тип == sel))).ToList();
            Skl.ItemsSource = filtered;
            StockCountText.Text = "Показано: " + filtered.Count + " из " + SKL.Count + " позиций";
        }

        private void Poisk3_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            ApplyStockFilter();
        }

        private void ComboBox3_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            ApplyStockFilter();
        }

        private void AddSkl_Click(object sender, RoutedEventArgs e)
        {
            var win = new SkladWindow(this, db) { Owner = this };
            win.ShowDialog();
            LoadData();
        }

        private void EditSkl_Click(object sender, RoutedEventArgs e)
        {
            var selected = Skl.SelectedItem as Склад;
            if (selected == null) { ShowToast("Выберите позицию склада", true); return; }
            var win = new SkladWindow(this, db, selected) { Owner = this };
            win.ShowDialog();
            LoadData();
        }

        private void DeleteSkl_Click(object sender, RoutedEventArgs e)
        {
            var selected = Skl.SelectedItem as Склад;
            if (selected == null) { ShowToast("Выберите позицию склада", true); return; }
            if (MessageBox.Show("Удалить позицию «" + selected.Наименование + "»?", "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                db.Склад.Remove(selected);
                db.SaveChanges();
                LoadData();
                ShowToast("Позиция удалена");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось удалить позицию: " + ex.Message, true);
            }
        }

        private void ExportStock_Click(object sender, RoutedEventArgs e)
        {
            var shown = Skl.ItemsSource as IEnumerable<Склад> ?? SKL;
            var rows = shown.Select(x => new[]
            {
                x.Наименование ?? "", x.Тип ?? "", x.Quantity.ToString(),
                x.Price.HasValue ? x.Price.Value.ToString("0.00") : "",
                x.RoomId.HasValue ? x.RoomId.Value.ToString() : "",
                x.Состояния != null ? x.Состояния.Наименование : "",
                x.ReceivedDate.ToString("dd.MM.yyyy")
            }).ToList();
            ExportCsv("Склад", new[] { "Наименование", "Тип", "Количество", "Цена", "Номер", "Состояние", "Получено" }, rows);
        }

        // ==================== СОТРУДНИКИ ====================

        private void ApplyStaffFilter()
        {
            if (Sot == null || SOT == null) return;
            string s = (Poisk4.Text ?? "").ToLower();
            string sel = ComboBox4.SelectedItem as string ?? "Все";
            var filtered = SOT.Where(u =>
                (((u.ФИО ?? "").ToLower().Contains(s)) ||
                 ((u.Login ?? "").ToLower().Contains(s)) ||
                 (u.Должности != null && (u.Должности.Наименование ?? "").ToLower().Contains(s)))
                && (sel == "Все" || (u.Должности != null && u.Должности.Наименование == sel))).ToList();
            Sot.ItemsSource = filtered;
            StaffCountText.Text = "Показано: " + filtered.Count + " из " + SOT.Count + " сотрудников";
        }

        private void Poisk4_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            ApplyStaffFilter();
        }

        private void ComboBox4_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            ApplyStaffFilter();
        }

        private void AddSot_Click(object sender, RoutedEventArgs e)
        {
            var win = new SotrWindow(this, db) { Owner = this };
            win.ShowDialog();
            LoadData();
        }

        private void EditSot_Click(object sender, RoutedEventArgs e)
        {
            var selected = Sot.SelectedItem as Сотрудники;
            if (selected == null) { ShowToast("Выберите сотрудника в таблице", true); return; }
            var win = new SotrWindow(this, db, selected) { Owner = this };
            win.ShowDialog();
            LoadData();
        }

        private void DeleteSot_Click(object sender, RoutedEventArgs e)
        {
            var selected = Sot.SelectedItem as Сотрудники;
            if (selected == null) { ShowToast("Выберите сотрудника в таблице", true); return; }
            if (currentUser != null && selected.Id == currentUser.Id) { ShowToast("Нельзя уволить самого себя", true); return; }
            if (MessageBox.Show("Удалить сотрудника «" + selected.ФИО + "»?", "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                db.Сотрудники.Remove(selected);
                db.SaveChanges();
                LoadData();
                ShowToast("Сотрудник удалён");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось удалить сотрудника (возможно, есть связанные заявки): " + ex.Message, true);
            }
        }

        // ==================== СПРАВОЧНИКИ ====================

        private void LoadRefsGrid()
        {
            if (RefTableBox.SelectedItem == null) return;
            string table = RefTableBox.SelectedItem.ToString();
            CurrentRefSelection = table;
            string s = (PoiskRef.Text ?? "").Trim().ToLower();
            switch (table)
            {
                case "ТипыОбслуживания":
                    RefGrid.ItemsSource = db.ТипыОбслуживания.ToList().Where(t => (t.Наименование ?? "").ToLower().Contains(s)).ToList();
                    break;
                case "Должности":
                    RefGrid.ItemsSource = db.Должности.ToList().Where(t => (t.Наименование ?? "").ToLower().Contains(s)).ToList();
                    break;
                case "СтатусыКомнат":
                    RefGrid.ItemsSource = db.СтатусыКомнат.ToList().Where(t => (t.Наименование ?? "").ToLower().Contains(s)).ToList();
                    break;
                case "Состояния":
                    RefGrid.ItemsSource = db.Состояния.ToList().Where(t => (t.Наименование ?? "").ToLower().Contains(s)).ToList();
                    break;
            }
            RefCountText.Text = "Записей: " + (RefGrid.Items.Count);
        }

        public void RefTableBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            LoadRefsGrid();
        }

        private void PoiskRef_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!loaded || suppressFilterEvents) return;
            LoadRefsGrid();
        }

        private object GetSelectedRefEntity()
        {
            if (RefTableBox.SelectedItem == null || RefGrid.SelectedItem == null) return null;
            return RefGrid.SelectedItem;
        }

        private void AddRef_Click(object sender, RoutedEventArgs e)
        {
            if (RefTableBox.SelectedItem == null) return;
            string table = RefTableBox.SelectedItem.ToString();
            var dlg = new RefEditor(this, db, table, null) { Owner = this };
            dlg.ShowDialog();
            LoadData();
        }

        private void EditRef_Click(object sender, RoutedEventArgs e)
        {
            var sel = GetSelectedRefEntity();
            if (sel == null) { ShowToast("Выберите запись в таблице", true); return; }
            if (RefTableBox.SelectedItem == null) return;
            string table = RefTableBox.SelectedItem.ToString();
            var dlg = new RefEditor(this, db, table, sel) { Owner = this };
            dlg.ShowDialog();
            LoadData();
        }

        private void DeleteRef_Click(object sender, RoutedEventArgs e)
        {
            var sel = GetSelectedRefEntity();
            if (sel == null) { ShowToast("Выберите запись в таблице", true); return; }
            if (MessageBox.Show("Удалить выбранную запись справочника?", "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                if (sel is ТипыОбслуживания t) db.ТипыОбслуживания.Remove(t);
                else if (sel is Должности d) db.Должности.Remove(d);
                else if (sel is СтатусыКомнат sc) db.СтатусыКомнат.Remove(sc);
                else if (sel is Состояния sd) db.Состояния.Remove(sd);
                db.SaveChanges();
                LoadData();
                ShowToast("Запись удалена");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось удалить запись (она используется в других таблицах): " + ex.Message, true);
            }
        }

        // ==================== ОТЧЁТЫ ====================

        private void EnsureReport()
        {
            if (reportSummary == null) BuildReport();
            else RenderReport();
        }

        private void BuildReport_Click(object sender, RoutedEventArgs e)
        {
            BuildReport();
        }

        private DateTime? ReportFromDate()
        {
            return ReportFrom.SelectedDate;
        }

        private void BuildReport()
        {
            if (!ReportFrom.SelectedDate.HasValue || !ReportTo.SelectedDate.HasValue)
            {
                ShowToast("Укажите начало и конец периода", true);
                return;
            }
            DateTime from = ReportFrom.SelectedDate.Value.Date;
            DateTime to = ReportTo.SelectedDate.Value.Date;
            if (to < from)
            {
                ShowToast("Дата окончания периода не может быть раньше начала", true);
                return;
            }
            try
            {
                reportRows = HotelReports.GetRoomReport(db, from, to);
                reportSummary = HotelReports.Summarize(reportRows, from, to);
                RenderReport();
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось построить отчёт: " + ex.Message, true);
            }
        }

        private void RenderReport()
        {
            if (reportSummary == null) return;
            var ru = CultureInfo.GetCultureInfo("ru-RU");
            ReportsGrid.ItemsSource = reportRows;
            RepLoad.Text = reportSummary.LoadPercent.ToString("0.#", ru) + " %";
            RepNights.Text = reportSummary.Nights.ToString();
            RepBookings.Text = reportSummary.Bookings.ToString();
            RepRevenue.Text = reportSummary.Revenue.ToString("N0", ru) + " ₽";
            ReportEmptyText.Visibility = reportRows.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            ReportPeriodText.Text = "Период: " + reportSummary.PeriodText + "   ·   средняя цена ночи: " +
                reportSummary.AvgPrice.ToString("N0", ru) + " ₽   ·   номеров в фонде: " + reportSummary.Rooms;
        }

        private bool ReportReady()
        {
            if (reportSummary == null || reportRows == null)
            {
                ShowToast("Сначала сформируйте отчёт за период", true);
                return false;
            }
            return true;
        }

        private void ExportReportExcel_Click(object sender, RoutedEventArgs e)
        {
            if (!ReportReady()) return;
            var dlg = new SaveFileDialog
            {
                Filter = "Excel (*.xlsx)|*.xlsx",
                FileName = "Отчёт_загрузка_" + DateTime.Now.ToString("yyyy-MM-dd") + ".xlsx"
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                var headers = new[] { "Номер", "Этаж", "Броней", "Ночей", "Выручка, ₽" };
                var rows = reportRows.Select(r => new object[]
                {
                    r.RoomNumber, r.FloorText, r.Bookings, r.Nights, r.Revenue
                }).ToList();
                rows.Add(new object[] { "ИТОГО", "", reportSummary.Bookings, reportSummary.Nights, reportSummary.Revenue });
                XlsxWriter.Write(dlg.FileName, "Отчёт", headers, rows);
                ShowToast("Excel-файл сохранён");
                OpenFile(dlg.FileName);
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось сохранить Excel: " + ex.Message, true);
            }
        }

        private void ExportReportPdf_Click(object sender, RoutedEventArgs e)
        {
            if (!ReportReady()) return;
            var dlg = new SaveFileDialog
            {
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = "Отчёт_загрузка_" + DateTime.Now.ToString("yyyy-MM-dd") + ".pdf"
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                PdfReport.Write(dlg.FileName, hotelName, reportSummary, reportRows);
                ShowToast("PDF-отчёт сохранён");
                OpenFile(dlg.FileName);
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось сохранить PDF: " + ex.Message, true);
            }
        }

        private static void OpenFile(string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch { }
        }

        // ==================== ЖУРНАЛ ====================

        private void LoadAudit()
        {
            try
            {
                var rows = HotelData.GetAudit(db, PoiskAudit.Text);
                AuditGrid.ItemsSource = rows;
                AuditCountText.Text = "Показано последних записей: " + rows.Count + " (не более 500)";
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось прочитать журнал: " + ex.Message, true);
            }
        }

        private void PoiskAudit_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!loaded) return;
            LoadAudit();
        }

        private void ExportAudit_Click(object sender, RoutedEventArgs e)
        {
            var rows = (AuditGrid.ItemsSource as IEnumerable<AuditRow>) ?? new List<AuditRow>();
            ExportCsv("Журнал_действий",
                new[] { "Когда", "Кто", "Действие", "Раздел", "Запись", "Детали" },
                rows.Select(r => new[]
                {
                    r.ChangedAt.ToString("dd.MM.yyyy HH:mm"), r.ChangedBy ?? "", r.ActionText, r.TableName ?? "",
                    r.RecordId ?? "", r.Details ?? ""
                }).ToList());
        }

        // ==================== НАСТРОЙКИ ====================

        private void LoadSettings()
        {
            try
            {
                var s = HotelReports.GetSettings(db);
                hotelName = GetSetting(s, "HotelName", "Гостиница");
                HotelNameBox.Text = hotelName;
                CityBox.Text = GetSetting(s, "City", "");
                AddressBox.Text = GetSetting(s, "Address", "");
                PhoneBox.Text = GetSetting(s, "Phone", "");
                EmailBox.Text = GetSetting(s, "Email", "");
                BrandSub.Text = hotelName;

                string dbName = db.Database.Connection.Database;
                string source = db.Database.Connection.DataSource;
                int rooms = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Комнаты");
                int guests = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Гости");
                int bookings = HotelData.Count(db, "SELECT COUNT(*) FROM dbo.Брони");
                DbInfoText.Text = "Сервер: " + source + " · база: " + dbName +
                    ". В базе: номеров — " + rooms + ", гостей — " + guests + ", броней — " + bookings +
                    ". Резервная копия сохраняется в выбранный файл .bak (BACKUP DATABASE).";
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось загрузить настройки: " + ex.Message, true);
            }
        }

        private static string GetSetting(Dictionary<string, string> s, string key, string fallback)
        {
            string v;
            return s.TryGetValue(key, out v) && !string.IsNullOrEmpty(v) ? v : fallback;
        }

        private void SaveSettings_Click(object sender, RoutedEventArgs e)
        {
            string name = (HotelNameBox.Text ?? "").Trim();
            if (name.Length < 2) { ShowToast("Укажите название отеля", true); HotelNameBox.Focus(); return; }
            try
            {
                HotelReports.SetSetting(db, "HotelName", name);
                HotelReports.SetSetting(db, "City", (CityBox.Text ?? "").Trim());
                HotelReports.SetSetting(db, "Address", (AddressBox.Text ?? "").Trim());
                HotelReports.SetSetting(db, "Phone", (PhoneBox.Text ?? "").Trim());
                HotelReports.SetSetting(db, "Email", (EmailBox.Text ?? "").Trim());
                hotelName = name;
                BrandSub.Text = name;
                AuditWriter.Write(db, "Настройки", "HotelName", "UPDATE", db.AuditUser, "Название отеля: " + name);
                ShowToast("Настройки сохранены");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось сохранить настройки: " + ex.Message, true);
            }
        }

        private void Backup_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Резервная копия SQL Server (*.bak)|*.bak",
                FileName = "Гостиница_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".bak"
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                var ctx = ((IObjectContextAdapter)db).ObjectContext;
                int? oldTimeout = ctx.CommandTimeout;
                ctx.CommandTimeout = 180;
                try
                {
                    db.Database.ExecuteSqlCommand("BACKUP DATABASE [" + db.Database.Connection.Database + "] TO DISK = N'" +
                        dlg.FileName.Replace("'", "''") + "' WITH INIT, FORMAT");
                }
                finally
                {
                    ctx.CommandTimeout = oldTimeout;
                }
                BackupPathText.Text = "Копия создана: " + dlg.FileName;
                AuditWriter.Write(db, "Настройки", "Backup", "INSERT", db.AuditUser, "Резервная копия: " + dlg.FileName);
                ShowToast("Резервная копия создана");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось создать копию: " + ex.Message, true);
            }
        }

        private void Restore_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Резервная копия SQL Server (*.bak)|*.bak|Все файлы (*.*)|*.*",
                Title = "Выберите файл резервной копии"
            };
            if (dlg.ShowDialog() != true) return;
            if (MessageBox.Show("Текущая база будет заменена содержимым выбранной копии. Продолжить?",
                    "Восстановление из копии", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            try
            {
                var builder = new SqlConnectionStringBuilder(db.Database.Connection.ConnectionString);
                string dbName = builder.InitialCatalog;
                builder.InitialCatalog = "master";
                using (var conn = new SqlConnection(builder.ConnectionString))
                {
                    conn.Open();
                    ExecOn(conn, "ALTER DATABASE [" + dbName + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE");
                    ExecOn(conn, "RESTORE DATABASE [" + dbName + "] FROM DISK = N'" + dlg.FileName.Replace("'", "''") + "' WITH REPLACE");
                    ExecOn(conn, "ALTER DATABASE [" + dbName + "] SET MULTI_USER");
                }

                db.Dispose();
                db = new ТестEntities();
                if (currentUser != null)
                {
                    db.AuditUser = currentUser.ФИО;
                    db.CurrentUserId = currentUser.Id;
                }
                LoadData();
                ShowToast("База восстановлена из копии");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось восстановить базу: " + ex.Message, true);
            }
        }

        private static void ExecOn(SqlConnection conn, string sql)
        {
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = sql;
                cmd.CommandTimeout = 180;
                cmd.ExecuteNonQuery();
            }
        }

        // ==================== ТЕМА, ВЫХОД, ЭКСПОРТ, УВЕДОМЛЕНИЯ ====================

        private void UpdateThemeLabels()
        {
            string theme = App.LoadTheme();
            string action = theme == "Dark" ? "Светлая тема" : "Тёмная тема";
            ThemeButton.Content = action;
            if (ThemeButton2 != null) ThemeButton2.Content = action;
        }

        private void ThemeButton_Click(object sender, RoutedEventArgs e)
        {
            string next = App.LoadTheme() == "Dark" ? "Light" : "Dark";
            App.ApplyTheme(next);
            App.SaveTheme(next);
            UpdateThemeLabels();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var login = new LoginWindow();
            login.Show();
            this.Close();
        }

        private void ExportCsv(string name, IEnumerable<string> headers, IEnumerable<string[]> rows)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = name + "_" + DateTime.Now.ToString("yyyy-MM-dd") + ".csv"
            };
            if (dlg.ShowDialog() != true) return;
            try
            {
                HotelData.ExportCsv(dlg.FileName, headers, rows);
                ShowToast("Файл CSV сохранён");
            }
            catch (Exception ex)
            {
                ShowToast("Не удалось сохранить CSV: " + ex.Message, true);
            }
        }

        private void ShowToast(string text, bool error = false)
        {
            ToastText.Text = text;
            ToastBorder.Background = (Brush)Application.Current.Resources[error ? "DangerBrush" : "SuccessBrush"];
            ToastBorder.Visibility = Visibility.Visible;
            if (toastTimer == null)
            {
                toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) };
                toastTimer.Tick += (s, a) => { toastTimer.Stop(); ToastBorder.Visibility = Visibility.Collapsed; };
            }
            toastTimer.Stop();
            toastTimer.Start();
        }
    }
}
