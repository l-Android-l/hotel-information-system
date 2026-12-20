using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;

namespace Гостиница
{
    public partial class GuestWindow : Window
    {
        private readonly ТестEntities db;
        private readonly GuestRow existing;

        public bool Saved { get; private set; }
        public int GuestId { get; private set; }

        public GuestWindow(ТестEntities db, GuestRow guest = null)
        {
            InitializeComponent();
            this.db = db;
            this.existing = guest;

            if (existing != null)
            {
                Title = "Редактирование гостя";
                TitleText.Text = "Редактирование гостя";
                FullNameBox.Text = existing.FullName ?? "";
                PhoneBox.Text = existing.Phone ?? "";
                EmailBox.Text = existing.Email ?? "";
                PassportBox.Text = existing.Passport ?? "";
                NotesBox.Text = existing.Notes ?? "";
                BirthPicker.SelectedDate = existing.BirthDate;
            }
        }

        private void ShowError(string text)
        {
            ErrorText.Text = text;
            ErrorText.Visibility = Visibility.Visible;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            string name = (FullNameBox.Text ?? "").Trim();
            string phone = (PhoneBox.Text ?? "").Trim();
            string email = (EmailBox.Text ?? "").Trim();
            string passport = (PassportBox.Text ?? "").Trim();
            string notes = (NotesBox.Text ?? "").Trim();

            if (name.Length < 3)
            {
                ShowError("Укажите ФИО гостя (не короче 3 символов).");
                FullNameBox.Focus();
                return;
            }
            if (phone.Length == 0 && email.Length == 0)
            {
                ShowError("Нужен хотя бы один контакт: телефон или email.");
                PhoneBox.Focus();
                return;
            }
            if (email.Length > 0 && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ShowError("Проверьте адрес email — он выглядит некорректно.");
                EmailBox.Focus();
                return;
            }
            if (BirthPicker.SelectedDate.HasValue && BirthPicker.SelectedDate.Value > DateTime.Today)
            {
                ShowError("Дата рождения не может быть в будущем.");
                return;
            }

            try
            {
                object birth = BirthPicker.SelectedDate.HasValue
                    ? (object)BirthPicker.SelectedDate.Value.Date
                    : DBNull.Value;

                if (existing == null)
                {
                    GuestId = db.Database.SqlQuery<int>(@"
INSERT INTO dbo.Гости (ФИО, Phone, Email, Passport, BirthDate, Notes)
VALUES (@p0, @p1, @p2, @p3, @p4, @p5);
SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        name, Null(phone), Null(email), Null(passport), birth, Null(notes)).First();

                    AuditWriter.Write(db, "Гости", GuestId.ToString(), "INSERT", db.AuditUser, "Гость: " + name);
                }
                else
                {
                    GuestId = existing.Id;
                    db.Database.ExecuteSqlCommand(@"
UPDATE dbo.Гости
SET ФИО = @p0, Phone = @p1, Email = @p2, Passport = @p3, BirthDate = @p4, Notes = @p5
WHERE Id = @p6",
                        name, Null(phone), Null(email), Null(passport), birth, Null(notes), existing.Id);

                    AuditWriter.Write(db, "Гости", existing.Id.ToString(), "UPDATE", db.AuditUser, "Гость: " + name);
                }

                Saved = true;
                DialogResult = true;
            }
            catch (Exception ex)
            {
                ShowError("Не удалось сохранить гостя: " + ex.Message);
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
