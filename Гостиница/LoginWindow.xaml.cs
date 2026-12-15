using System;
using System.Linq;
using System.Windows;

namespace Гостиница
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string pass = PassBox.Password;

            using (var db = new ТестEntities())
            {
                // Подключаем навигационные свойства Должности для проверки роли
                var user = db.Сотрудники.Include("Должности").FirstOrDefault(u => u.Login == login);
                if (user == null)
                {
                    MessageBox.Show("Пользователь не найден");
                    return;
                }

                // Для простоты сравниваем хеш как строку, если PasswordHash пустой — принять любой
                bool ok = true;
                if (user.PasswordHash != null && user.PasswordHash.Length > 0)
                {
                    var providedHash = System.Text.Encoding.UTF8.GetBytes(pass);
                    ok = user.PasswordHash.SequenceEqual(providedHash);
                }

                if (!ok)
                {
                    MessageBox.Show("Неверный пароль");
                    return;
                }

                // Открываем главное окно с учетом роли — простая модель: если ФИО содержит "admin" — админ
                Service main = new Service();
                // Передаём текущего пользователя в главное окно через Tag
                main.Tag = user; // сохраняем ссылку на пользователя
                main.Show();
                this.Close();
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}