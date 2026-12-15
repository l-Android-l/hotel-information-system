using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Data.Entity;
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
    /// Логика взаимодействия для Service.xaml
    /// </summary>
    public partial class Service : Window
    {
        public ТестEntities db = new ТестEntities();
        public string CurrentRefSelection { get; set; }
        private List<Обслуживание> all;
        private List<Комнаты> KOM;
        private List<Склад> SKL;
        private List<Сотрудники> SOT;

        public Service()
        {
            InitializeComponent();
            db = new ТестEntities();

            // Загружаем и применяем сохраненную тему при старте
            App.ApplyTheme(App.LoadTheme());
            LoadData();

            ComboBox1.Items.Add("Все");
            var authors = db.ТипыОбслуживания.Select(t => t.Наименование).Distinct().ToList();
            foreach (var author in authors)
            {
                ComboBox1.Items.Add(author);
            }
            ComboBox1.SelectedIndex = 0;

            this.Loaded += Service_Loaded;
        }

        private void Service_Loaded(object sender, RoutedEventArgs e)
        {
            var user = this.Tag as Сотрудники;
            bool isAdmin = false;
            if (user != null && user.Должности != null && user.Должности.Наименование != null && user.Должности.Наименование.ToLower().Contains("admin"))
            {
                isAdmin = true;
            }

            // Показать ФИО текущего пользователя
            try
            {
                if (user != null && UserNameTextBlock != null)
                {
                    UserNameTextBlock.Text = user.ФИО ?? "";
                    UpdateUserForeground();
                }
            }
            catch { }

            // Скрываем или показываем элементы управления в зависимости от роли
            void SetVisibility(string name, bool allow)
            {
                var btn = this.FindName(name) as Button;
                if (btn != null) btn.Visibility = allow ? Visibility.Visible : Visibility.Collapsed;
            }

            SetVisibility("AddButton", isAdmin);
            SetVisibility("EditButton", isAdmin);
            SetVisibility("DeleteButton", isAdmin);

            SetVisibility("AddKomButton", isAdmin);
            SetVisibility("EditKomButton", isAdmin);
            SetVisibility("DeleteKomButton", isAdmin);

            SetVisibility("AddSklButton", isAdmin);
            SetVisibility("EditSklButton", isAdmin);
            SetVisibility("DeleteSklButton", isAdmin);

            SetVisibility("AddSotButton", isAdmin);
            SetVisibility("EditSotButton", isAdmin);
            SetVisibility("DeleteSotButton", isAdmin);

            var refTab = this.FindName("RefTab") as TabItem;
            if (refTab != null) refTab.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        // Вынес обновление цвета текста в отдельный метод, чтобы вызывать и при клике
        private void UpdateUserForeground()
        {
            try
            {
                var headerBrush = Application.Current.Resources["HeaderBrush"] as System.Windows.Media.Brush;
                if (headerBrush != null && UserNameTextBlock != null)
                    UserNameTextBlock.Foreground = headerBrush;
            }
            catch { }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            var login = new LoginWindow();
            login.Show();
            this.Close();
        }

        private void ThemeButton_Click(object sender, RoutedEventArgs e)
        {
            // Переключаем тему между Light и Dark через ваш глобальный класс App
            var current = App.LoadTheme();
            var next = current == "Dark" ? "Light" : "Dark";

            App.ApplyTheme(next);
            App.SaveTheme(next);

            // Сразу обновляем цвет текста пользователя под новую тему
            UpdateUserForeground();
        }

        public void LoadData()
        {
            all = db.Обслуживание.Include("ТипыОбслуживания").ToList();
            Obsl.ItemsSource = all;

            KOM = db.Комнаты.Include("СтатусыКомнат").ToList();
            Kom.ItemsSource = KOM;

            SKL = db.Склад.Include("Состояния").ToList();
            Skl.ItemsSource = SKL;

            SOT = db.Сотрудники.Include("Должности").ToList();
            Sot.ItemsSource = SOT;

            ComboBox2.Items.Clear();
            ComboBox2.Items.Add("Все");
            var statuses = db.СтатусыКомнат.Select(s => s.Наименование).Distinct().ToList();
            foreach (var st in statuses) ComboBox2.Items.Add(st);
            ComboBox2.SelectedIndex = 0;

            ComboBox3.Items.Clear();
            ComboBox3.Items.Add("Все");
            var sklTypes = db.Склад.Select(s => s.Тип).Where(t => t != null).Distinct().ToList();
            foreach (var t in sklTypes) ComboBox3.Items.Add(t);
            ComboBox3.SelectedIndex = 0;

            ComboBox4.Items.Clear();
            ComboBox4.Items.Add("Все");
            var positions = db.Должности.Select(d => d.Наименование).Distinct().ToList();
            foreach (var p in positions) ComboBox4.Items.Add(p);
            ComboBox4.SelectedIndex = 0;

            string currentRef = null;
            if (!string.IsNullOrEmpty(this.CurrentRefSelection)) currentRef = this.CurrentRefSelection;
            else if (RefTableBox != null && RefTableBox.SelectedItem != null) currentRef = RefTableBox.SelectedItem.ToString();

            var refItems = new[] { "ТипыОбслуживания", "Должности", "СтатусыКомнат", "Состояния" };
            RefTableBox.Items.Clear();
            foreach (var it in refItems) RefTableBox.Items.Add(it);

            if (!string.IsNullOrEmpty(currentRef) && refItems.Contains(currentRef))
            {
                RefTableBox.SelectedItem = currentRef;
                RefTableBox_SelectionChanged(null, null);
            }
            else
            {
                RefTableBox.SelectedIndex = 0;
            }
        }

        private void Poisk2_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Poisk2 == null || Kom == null || KOM == null) return;
            string s = Poisk2.Text.ToLower();
            var filtered = KOM.Where(k => (k.RoomNumber != null && k.RoomNumber.ToLower().Contains(s)) ||
                k.Floor.ToString().ToLower().Contains(s) ||
                (k.СтатусыКомнат != null && k.СтатусыКомнат.Наименование.ToLower().Contains(s))).ToList();
            Kom.ItemsSource = filtered;
        }

        private void ComboBox2_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (KOM == null || ComboBox2.SelectedItem == null) return;
            string sel = ComboBox2.SelectedItem.ToString();
            if (sel == "Все") Kom.ItemsSource = KOM;
            else Kom.ItemsSource = KOM.Where(k => k.СтатусыКомнат != null && k.СтатусыКомнат.Наименование == sel).ToList();
        }

        private void Poisk3_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Poisk3 == null || Skl == null || SKL == null) return;
            string s = Poisk3.Text.ToLower();
            var filtered = SKL.Where(x => (x.Наименование != null && x.Наименование.ToLower().Contains(s)) ||
                (x.Тип != null && x.Тип.ToLower().Contains(s)) ||
                (x.Состояния != null && x.Состояния.Наименование.ToLower().Contains(s))).ToList();
            Skl.ItemsSource = filtered;
        }

        private void ComboBox3_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SKL == null || ComboBox3.SelectedItem == null) return;
            string sel = ComboBox3.SelectedItem.ToString();
            if (sel == "Все") Skl.ItemsSource = SKL;
            else Skl.ItemsSource = SKL.Where(x => x.Тип != null && x.Тип == sel).ToList();
        }

        private void Poisk4_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Poisk4 == null || Sot == null || SOT == null) return;
            string s = Poisk4.Text.ToLower();
            var filtered = SOT.Where(u => (u.ФИО != null && u.ФИО.ToLower().Contains(s)) ||
                (u.Login != null && u.Login.ToLower().Contains(s)) ||
                (u.Должности != null && u.Должности.Наименование.ToLower().Contains(s))).ToList();
            Sot.ItemsSource = filtered;
        }

        private void ComboBox4_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (SOT == null || ComboBox4.SelectedItem == null) return;
            string sel = ComboBox4.SelectedItem.ToString();
            if (sel == "Все") Sot.ItemsSource = SOT;
            else Sot.ItemsSource = SOT.Where(u => u.Должности != null && u.Должности.Наименование == sel).ToList();
        }

        public void RefTableBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (RefTableBox.SelectedItem == null) return;
            this.CurrentRefSelection = RefTableBox.SelectedItem.ToString();
            string table = RefTableBox.SelectedItem.ToString();
            switch (table)
            {
                case "ТипыОбслуживания":
                    RefGrid.ItemsSource = db.ТипыОбслуживания.ToList();
                    break;
                case "Должности":
                    RefGrid.ItemsSource = db.Должности.ToList();
                    break;
                case "СтатусыКомнат":
                    RefGrid.ItemsSource = db.СтатусыКомнат.ToList();
                    break;
                case "Состояния":
                    RefGrid.ItemsSource = db.Состояния.ToList();
                    break;
            }
        }

        private void PoiskRef_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (RefTableBox.SelectedItem == null || RefGrid == null) return;
            string table = RefTableBox.SelectedItem.ToString();
            string s = PoiskRef.Text.ToLower();
            switch (table)
            {
                case "ТипыОбслуживания":
                    RefGrid.ItemsSource = db.ТипыОбслуживания.Where(t => t.Наименование.ToLower().Contains(s)).ToList();
                    break;
                case "Должности":
                    RefGrid.ItemsSource = db.Должности.Where(t => t.Наименование.ToLower().Contains(s)).ToList();
                    break;
                case "СтатусыКомнат":
                    RefGrid.ItemsSource = db.СтатусыКомнат.Where(t => t.Наименование.ToLower().Contains(s)).ToList();
                    break;
                case "Состояния":
                    RefGrid.ItemsSource = db.Состояния.Where(t => t.Наименование.ToLower().Contains(s)).ToList();
                    break;
            }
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
            var dlg = new RefEditor(this, db, table, null);
            dlg.Owner = this;
            dlg.ShowDialog();
        }

        private void EditRef_Click(object sender, RoutedEventArgs e)
        {
            var sel = GetSelectedRefEntity();
            if (sel == null) { MessageBox.Show("Выберите запись"); return; }
            if (RefTableBox.SelectedItem == null) return;
            string table = RefTableBox.SelectedItem.ToString();
            var dlg = new RefEditor(this, db, table, sel);
            dlg.Owner = this;
            dlg.ShowDialog();
        }

        private void DeleteRef_Click(object sender, RoutedEventArgs e)
        {
            var sel = GetSelectedRefEntity();
            if (sel == null) { MessageBox.Show("Выберите запись"); return; }
            if (sel is ТипыОбслуживания t) { db.ТипыОбслуживания.Remove(t); }
            else if (sel is Должности d) { db.Должности.Remove(d); }
            else if (sel is СтатусыКомнат sc) { db.СтатусыКомнат.Remove(sc); }
            else if (sel is Состояния sd) { db.Состояния.Remove(sd); }
            db.SaveChanges();
            LoadData();
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
            Dob_Obsl Ob = new Dob_Obsl(this);
            Ob.Show();
        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            Обслуживание selected = Obsl.SelectedItem as Обслуживание;
            if (selected != null)
            {
                Redact_Obsl redact = new Redact_Obsl(selected, this, db);
                redact.ShowDialog();
            }
            else
            {
                MessageBox.Show("Выберите запись для редактирования");
            }
        }

        private void Button_Click_2(object sender, RoutedEventArgs e)
        {
            Обслуживание sel = (Обслуживание)Obsl.SelectedItem;
            if (sel == null)
            {
                MessageBox.Show("Вы не выбрали категорию, которую хотите удалить.");
                return;
            }
            var res = MessageBox.Show("Вы уверены, что хотите удалить выбранную запись?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res != MessageBoxResult.Yes) return;
            db.Обслуживание.Remove(sel);
            db.SaveChanges();
            LoadData();
        }

        private void AddKom_Click(object sender, RoutedEventArgs e)
        {
            var win = new KomnataWindow(this, db);
            win.ShowDialog();
        }

        private void EditKom_Click(object sender, RoutedEventArgs e)
        {
            var selected = Kom.SelectedItem as Комнаты;
            if (selected == null)
            {
                MessageBox.Show("Выберите комнату для редактирования");
                return;
            }
            var win = new KomnataWindow(this, db, selected);
            win.ShowDialog();
        }

        private void DeleteKom_Click(object sender, RoutedEventArgs e)
        {
            var selected = Kom.SelectedItem as Комнаты;
            if (selected == null) { MessageBox.Show("Выберите комнату"); return; }
            var res = MessageBox.Show("Вы уверены, что хотите удалить выбранную комнату?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res != MessageBoxResult.Yes) return;
            db.Комнаты.Remove(selected);
            db.SaveChanges();
            LoadData();
        }

        private void AddSkl_Click(object sender, RoutedEventArgs e)
        {
            var win = new SkladWindow(this, db);
            win.ShowDialog();
        }

        private void EditSkl_Click(object sender, RoutedEventArgs e)
        {
            var selected = Skl.SelectedItem as Склад;
            if (selected == null) { MessageBox.Show("Выберите элемент склада"); return; }
            var win = new SkladWindow(this, db, selected);
            win.ShowDialog();
        }

        private void DeleteSkl_Click(object sender, RoutedEventArgs e)
        {
            var selected = Skl.SelectedItem as Склад;
            if (selected == null) { MessageBox.Show("Выберите элемент склада"); return; }
            var res = MessageBox.Show("Вы уверены, что хотите удалить выбранный элемент склада?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res != MessageBoxResult.Yes) return;
            db.Склад.Remove(selected);
            db.SaveChanges();
            LoadData();
        }

        private void AddSot_Click(object sender, RoutedEventArgs e)
        {
            var win = new SotrWindow(this, db);
            win.ShowDialog();
        }

        private void EditSot_Click(object sender, RoutedEventArgs e)
        {
            var selected = Sot.SelectedItem as Сотрудники;
            if (selected == null) { MessageBox.Show("Выберите сотрудника"); return; }
            var win = new SotrWindow(this, db, selected);
            win.ShowDialog();
        }

        private void DeleteSot_Click(object sender, RoutedEventArgs e)
        {
            var selected = Sot.SelectedItem as Сотрудники;
            if (selected == null) { MessageBox.Show("Выберите сотрудника"); return; }
            var res = MessageBox.Show("Вы уверены, что хотите удалить выбранного сотрудника?", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (res != MessageBoxResult.Yes) return;
            db.Сотрудники.Remove(selected);
            db.SaveChanges();
            LoadData();
        }

        private void Poisk_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Poisk1 == null || Obsl == null || all == null) return;
            string s = Poisk1.Text.ToLower();

            var filteredList = all.Where(user => user.RoomId.ToString().ToLower().Contains(s) ||
                user.EmployeeId.ToString().ToLower().Contains(s) ||
                (user.ТипыОбслуживания != null && user.ТипыОбслуживания.Наименование.ToLower().Contains(s))).ToList();

            Obsl.ItemsSource = filteredList;
        }

        private void ComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (all == null || ComboBox1.SelectedItem == null) return;

            string selectedCategory = ComboBox1.SelectedItem.ToString();

            if (selectedCategory == "Все")
            {
                Obsl.ItemsSource = all;
            }
            else
            {
                var filteredProducts = all.Where(p => p.ТипыОбслуживания != null && p.ТипыОбслуживания.Наименование == selectedCategory).ToList();
                Obsl.ItemsSource = filteredProducts;
            }
        }
    }
}