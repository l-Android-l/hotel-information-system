using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace Гостиница
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            Loaded += (s, e) => LoginBox.Focus();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed) DragMove();
        }

        private void PassBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) Login_Click(sender, e);
        }

        private void ShowError(string text)
        {
            ErrorText.Text = text;
            ErrorText.Visibility = Visibility.Visible;
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            ErrorText.Visibility = Visibility.Collapsed;

            string login = (LoginBox.Text ?? "").Trim();
            string pass = PassBox.Password ?? "";

            if (login.Length == 0)
            {
                ShowError("Введите логин.");
                LoginBox.Focus();
                return;
            }
            if (pass.Length == 0)
            {
                ShowError("Введите пароль.");
                PassBox.Focus();
                return;
            }

            try
            {
                using (var db = new ТестEntities())
                {
                    var user = db.Сотрудники.Include("Должности").FirstOrDefault(u => u.Login == login);
                    if (user == null)
                    {
                        ShowError("Пользователь с таким логином не найден.");
                        return;
                    }
                    if (user.FireDate.HasValue)
                    {
                        ShowError("Учётная запись сотрудника закрыта (сотрудник уволен). Обратитесь к администратору.");
                        return;
                    }

                    if (!PasswordHasher.Verify(user.PasswordHash, pass))
                    {
                        ShowError("Неверный пароль. Проверьте раскладку клавиатуры и Caps Lock.");
                        PassBox.SelectAll();
                        PassBox.Focus();
                        return;
                    }

                    // Старые пароли (UTF-8-байты) при успешном входе автоматически обновляются на SHA-256.
                    if (PasswordHasher.IsLegacy(user.PasswordHash))
                    {
                        try
                        {
                            user.PasswordHash = PasswordHasher.Hash(pass);
                            db.AuditUser = user.ФИО;
                            db.CurrentUserId = user.Id;
                            db.SaveChanges();
                        }
                        catch
                        {
                            // Не блокируем вход, если обновление хеша не удалось.
                        }
                    }

                    // Фиксируем факт входа в журнале действий.
                    AuditWriter.Write(db, "Сотрудники", user.Id.ToString(), "LOGIN", user.ФИО,
                        "Вход в систему: " + login + " · роль: " + Access.Title(Access.Parse(ReadRoleCode(db, user.PositionId))));

                    var main = new Service();
                    main.Tag = user;
                    main.Show();
                    Close();
                }
            }
            catch (Exception ex)
            {
                ShowError("Не удалось подключиться к базе данных: " + ex.Message);
            }
        }

        private static string ReadRoleCode(ТестEntities db, int? positionId)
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

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}
