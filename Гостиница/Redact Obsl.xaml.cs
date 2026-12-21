using System;
using System.Linq;
using System.Windows;

namespace Гостиница
{
    /// <summary>
    /// Логика взаимодействия для Redact_Obsl.xaml
    /// </summary>
    public partial class Redact_Obsl : Window
    {
        public ТестEntities db;
        private Обслуживание us = null;
        private Service mainWindow;

        public Redact_Obsl(Обслуживание ob, Service mainWindow, ТестEntities context)
        {
            InitializeComponent();

            // Заполняем поля данными из выбранной записи
            date.SelectedDate = ob.ServiceDate;

            // Заполнить списки
            var employees = context.Сотрудники.Select(s => new { s.Id, s.ФИО }).ToList();
            var empCtrl = this.FindName("EmployeeBox") as System.Windows.Controls.ComboBox;
            if (empCtrl != null)
            {
                empCtrl.ItemsSource = employees;
                empCtrl.DisplayMemberPath = "ФИО";
                empCtrl.SelectedValuePath = "Id";
                empCtrl.SelectedValue = ob.EmployeeId;
            }

            var types = context.ТипыОбслуживания.Select(t => new { t.Id, t.Наименование }).ToList();
            var typeCtrl = this.FindName("TypeBox") as System.Windows.Controls.ComboBox;
            if (typeCtrl != null)
            {
                typeCtrl.ItemsSource = types;
                typeCtrl.DisplayMemberPath = "Наименование";
                typeCtrl.SelectedValuePath = "Id";
                typeCtrl.SelectedValue = ob.TypeId;
            }

            var rooms = context.Комнаты.Select(r => new { r.Id, r.RoomNumber }).ToList();
            var roomCtrl = this.FindName("RoomBox") as System.Windows.Controls.ComboBox;
            if (roomCtrl != null)
            {
                roomCtrl.ItemsSource = rooms;
                roomCtrl.DisplayMemberPath = "RoomNumber";
                roomCtrl.SelectedValuePath = "Id";
                roomCtrl.SelectedValue = ob.RoomId;
            }

            us = ob;
            db = context;
            this.mainWindow = mainWindow;
        }

        private void ShowError(string msg)
        {
            ErrorText.Text = msg;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Text = "";
            try
            {
                // Находим запись в базе данных
                var product = db.Обслуживание.Find(us.Id);

                if (product == null)
                {
                    ShowError("Запись не найдена в базе данных");
                    return;
                }

                // Проверка номера комнаты
                var roomSel = this.FindName("RoomBox") as System.Windows.Controls.ComboBox;
                if (roomSel == null || roomSel.SelectedValue == null || !int.TryParse(roomSel.SelectedValue.ToString(), out int roomId))
                {
                    ShowError("Выберите комнату");
                    return;
                }
                product.RoomId = roomId;

                // Проверка сотрудника
                var empSel = this.FindName("EmployeeBox") as System.Windows.Controls.ComboBox;
                if (empSel == null || empSel.SelectedValue == null || !int.TryParse(empSel.SelectedValue.ToString(), out int employeeId))
                {
                    ShowError("Выберите сотрудника");
                    return;
                }
                product.EmployeeId = employeeId;

                // Проверка даты
                if (date.SelectedDate == null)
                {
                    ShowError("Выберите дату");
                    return;
                }
                product.ServiceDate = date.SelectedDate.Value;

                // Проверка типа обслуживания
                var typeSel = this.FindName("TypeBox") as System.Windows.Controls.ComboBox;
                if (typeSel == null)
                {
                    ShowError("Тип обслуживания не найден");
                    return;
                }

                if (typeSel.SelectedValue == null)
                {
                    var typeName = typeSel.Text.Trim();
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        ShowError("Введите или выберите тип обслуживания");
                        return;
                    }
                    var type = db.ТипыОбслуживания.FirstOrDefault(t => t.Наименование == typeName);
                    if (type == null)
                    {
                        type = new ТипыОбслуживания { Наименование = typeName };
                        db.ТипыОбслуживания.Add(type);
                        db.SaveChanges();
                    }
                    product.TypeId = type.Id;
                }
                else
                {
                    product.TypeId = (int)typeSel.SelectedValue;
                }

                // Сохраняем изменения в базе данных
                db.SaveChanges();

                // Обновляем данные в главном окне
                if (mainWindow != null)
                {
                    mainWindow.LoadData();
                }

                Close();
            }
            catch (Exception ex)
            {
                ShowError("Ошибка при сохранении: " + ex.Message);
            }
        }
    }
}
