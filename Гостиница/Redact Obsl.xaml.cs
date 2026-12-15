using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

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
            var empCtrl = this.FindName("EmployeeBox") as ComboBox;
            if (empCtrl != null)
            {
                empCtrl.ItemsSource = employees;
                empCtrl.DisplayMemberPath = "ФИО";
                empCtrl.SelectedValuePath = "Id";
                empCtrl.SelectedValue = ob.EmployeeId;
            }

            var types = context.ТипыОбслуживания.Select(t => new { t.Id, t.Наименование }).ToList();
            var typeCtrl = this.FindName("TypeBox") as ComboBox;
            if (typeCtrl != null)
            {
                typeCtrl.ItemsSource = types;
                typeCtrl.DisplayMemberPath = "Наименование";
                typeCtrl.SelectedValuePath = "Id";
                typeCtrl.SelectedValue = ob.TypeId;
            }

            var rooms = context.Комнаты.Select(r => new { r.Id, r.RoomNumber }).ToList();
            var roomCtrl = this.FindName("RoomBox") as ComboBox;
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

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Находим запись в базе данных
                var product = db.Обслуживание.Find(us.Id);

                if (product == null)
                {
                    MessageBox.Show("Запись не найдена в базе данных");
                    return;
                }

                // Преобразуем и проверяем введенные значения

                // Проверка номера комнаты
                var roomSel = this.FindName("RoomBox") as ComboBox;
                if (roomSel == null || roomSel.SelectedValue == null || !int.TryParse(roomSel.SelectedValue.ToString(), out int roomId))
                {
                    MessageBox.Show("Выберите комнату");
                    return;
                }
                product.RoomId = roomId;

                // Проверка сотрудника
                var empSel = this.FindName("EmployeeBox") as ComboBox;
                if (empSel == null || empSel.SelectedValue == null || !int.TryParse(empSel.SelectedValue.ToString(), out int employeeId))
                {
                    MessageBox.Show("Выберите сотрудника");
                    return;
                }
                product.EmployeeId = employeeId;

                // Проверка даты
                if (date.SelectedDate == null)
                {
                    MessageBox.Show("Выберите дату");
                    return;
                }
                product.ServiceDate = date.SelectedDate.Value;

                // Проверка типа обслуживания
                var typeSel = this.FindName("TypeBox") as ComboBox;
                if (typeSel == null)
                {
                    MessageBox.Show("Тип контроля не найден");
                    return;
                }

                if (typeSel.SelectedValue == null)
                {
                    var typeName = typeSel.Text;
                    if (string.IsNullOrWhiteSpace(typeName))
                    {
                        MessageBox.Show("Введите или выберите тип обслуживания");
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

                // Закрываем окно редактирования
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении: {ex.Message}");
            }
        }
    }
}