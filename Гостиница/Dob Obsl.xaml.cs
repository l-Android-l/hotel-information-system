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
    /// Логика взаимодействия для Dob_Obsl.xaml
    /// </summary>
    public partial class Dob_Obsl : Window
    {
        public ТестEntities db = new ТестEntities();
        private Service mainWindow;

        // Конструктор с параметром для передачи ссылки на главное окно
        public Dob_Obsl(Service parent)
        {
            InitializeComponent();
            mainWindow = parent; // Сохраняем ссылку на родительское окно
            // Заполнить список сотрудников и типов обслуживания (через FindName)
            var empCtrl = this.FindName("EmployeeBox") as ComboBox;
            var typeCtrl = this.FindName("TypeBox") as ComboBox;
            var roomCtrl = this.FindName("RoomBox") as ComboBox;

            var employees = db.Сотрудники.Select(s => new { s.Id, s.ФИО }).ToList();
            if (empCtrl != null)
            {
                empCtrl.ItemsSource = employees;
                empCtrl.DisplayMemberPath = "ФИО";
                empCtrl.SelectedValuePath = "Id";
            }

            var types = db.ТипыОбслуживания.Select(t => new { t.Id, t.Наименование }).ToList();
            if (typeCtrl != null)
            {
                typeCtrl.ItemsSource = types;
                typeCtrl.DisplayMemberPath = "Наименование";
                typeCtrl.SelectedValuePath = "Id";
            }

            var rooms = db.Комнаты.Select(r => new { r.Id, r.RoomNumber }).ToList();
            if (roomCtrl != null)
            {
                roomCtrl.ItemsSource = rooms;
                roomCtrl.DisplayMemberPath = "RoomNumber";
                roomCtrl.SelectedValuePath = "Id";
            }
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            // Берём выбранную комнату
            var roomSel = this.FindName("RoomBox") as ComboBox;
            if (roomSel == null || roomSel.SelectedValue == null || !int.TryParse(roomSel.SelectedValue.ToString(), out int Nom))
            {
                MessageBox.Show("Выберите комнату");
                return;
            }

            // Берём выбранного сотрудника
            var empSel = this.FindName("EmployeeBox") as ComboBox;
            if (empSel == null || empSel.SelectedValue == null || !int.TryParse(empSel.SelectedValue.ToString(), out int ID))
            {
                MessageBox.Show("Выберите сотрудника");
                return;
            }

            // Проверяем, что дата выбрана
            DateTime? Date = date.SelectedDate;
            if (Date == null)
            {
                MessageBox.Show("Выберите дату");
                return;
            }

            var typeSel = this.FindName("TypeBox") as ComboBox;
            if (typeSel == null || (typeSel.SelectedValue == null && string.IsNullOrWhiteSpace(typeSel.Text)))
            {
                MessageBox.Show("Выберите или введите тип обслуживания");
                return;
            }

            int typeId = typeSel.SelectedValue != null ? (int)typeSel.SelectedValue : -1;

            Обслуживание ob = new Обслуживание();
            ob.RoomId = Nom;
            ob.EmployeeId = ID;
            ob.ServiceDate = Date.Value;

            if (typeId == -1)
            {
                // создаём новый тип
                var typeName = typeSel.Text;
                var newType = db.ТипыОбслуживания.FirstOrDefault(t => t.Наименование == typeName);
                if (newType == null)
                {
                    newType = new ТипыОбслуживания { Наименование = typeName };
                    db.ТипыОбслуживания.Add(newType);
                    db.SaveChanges();
                }
                ob.TypeId = newType.Id;
            }
            else
            {
                ob.TypeId = typeId;
            }

            db.Обслуживание.Add(ob);
            db.SaveChanges();

            // Проверяем, что ссылка на главное окно не null
            if (mainWindow != null)
            {
                mainWindow.LoadData(); // Обновляем данные в главном окне
            }

            this.Close();
        }
    }
}