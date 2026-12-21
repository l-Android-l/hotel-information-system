using System;
using System.Linq;
using System.Windows;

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
            mainWindow = parent;

            var empCtrl = this.FindName("EmployeeBox") as System.Windows.Controls.ComboBox;
            var typeCtrl = this.FindName("TypeBox") as System.Windows.Controls.ComboBox;
            var roomCtrl = this.FindName("RoomBox") as System.Windows.Controls.ComboBox;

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
                // Берём выбранную комнату
                var roomSel = this.FindName("RoomBox") as System.Windows.Controls.ComboBox;
                if (roomSel == null || roomSel.SelectedValue == null || !int.TryParse(roomSel.SelectedValue.ToString(), out int Nom))
                {
                    ShowError("Выберите комнату");
                    return;
                }

                // Берём выбранного сотрудника
                var empSel = this.FindName("EmployeeBox") as System.Windows.Controls.ComboBox;
                if (empSel == null || empSel.SelectedValue == null || !int.TryParse(empSel.SelectedValue.ToString(), out int ID))
                {
                    ShowError("Выберите сотрудника");
                    return;
                }

                // Проверяем, что дата выбрана
                DateTime? Date = date.SelectedDate;
                if (Date == null)
                {
                    ShowError("Выберите дату");
                    return;
                }

                var typeSel = this.FindName("TypeBox") as System.Windows.Controls.ComboBox;
                if (typeSel == null || (typeSel.SelectedValue == null && string.IsNullOrWhiteSpace(typeSel.Text)))
                {
                    ShowError("Выберите или введите тип обслуживания");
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
                    var typeName = typeSel.Text.Trim();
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

                if (mainWindow != null)
                {
                    mainWindow.LoadData();
                }

                this.Close();
            }
            catch (Exception ex)
            {
                ShowError("Не удалось добавить обслуживание: " + ex.Message);
            }
        }
    }
}
