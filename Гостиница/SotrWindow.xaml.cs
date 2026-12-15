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
                FioBox.Text = sot.ФИО;
                PositionBox.SelectedValue = sot.PositionId;
                LoginBox.Text = sot.Login;
                // Password hash is not exposed; allow setting a new password
                HireDateBox.SelectedDate = sot.HireDate;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FioBox.Text)) { MessageBox.Show("Введите ФИО"); return; }
            if (string.IsNullOrWhiteSpace(LoginBox.Text)) { MessageBox.Show("Введите логин"); return; }

            if (sot == null)
            {
                sot = new Сотрудники();
                db.Сотрудники.Add(sot);
            }

            sot.ФИО = FioBox.Text;
            sot.PositionId = PositionBox.SelectedValue != null ? (int?)PositionBox.SelectedValue : null;
            sot.Login = LoginBox.Text;
            if (!string.IsNullOrEmpty(PassBox.Password)) sot.PasswordHash = System.Text.Encoding.UTF8.GetBytes(PassBox.Password);
            sot.HireDate = HireDateBox.SelectedDate ?? DateTime.Now;

            db.SaveChanges();
            main.LoadData();
            this.Close();
        }
    }
}