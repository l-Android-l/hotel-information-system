using System;
using System.Linq;
using System.Windows;

namespace Гостиница
{
    public partial class SotrWindow : Window
    {
        private ТестEntities db;
        private Сотрудники sot;
        private Service main;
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
            }
            else
            {
                TitleText.Text = "Новый сотрудник";
                SubtitleText.Text = "Логин и пароль для входа в систему";
                Title = "Сотрудник — добавление";
            }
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
