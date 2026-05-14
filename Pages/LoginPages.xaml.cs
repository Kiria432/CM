using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;
using System.Windows;
using System.Windows.Controls;

namespace Consent_Manager.Pages
{
    public partial class LoginPages : Page
    {
        public event Action<Users>? LoginSuccess;

        public LoginPages()
        {
            InitializeComponent();
        }
        private async void btnPassword_Click(object sender, RoutedEventArgs e)
        {
            string login = txbLogin.Text.Trim();
            string password = psbPassword.Password;

            if (string.IsNullOrWhiteSpace(login))
            {
                MessageBox.Show("Введите логин", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                txbLogin.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Введите пароль", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                psbPassword.Focus();
                return;
            }
            btnPassword.IsEnabled = false;
            btnPassword.Content = "Вход...";
            try
            {
                // SQL запрос для авторизации
                string sql = @"
                    SELECT id, login, password, full_name, email, roles_id, is_active, created_at
                    FROM ""KiryakovaPRB"".users 
                    WHERE login = @login AND password = @password AND is_active = true";
                var parameters = new[]
                {
                    new NpgsqlParameter("@login", login),
                    new NpgsqlParameter("@password", password)
                };
                // Используем Entity.Execute для получения пользователя
                var users = await System.Threading.Tasks.Task.Run(() => Entity.Execute<Users>(sql, parameters));
                var user = users.FirstOrDefault();
                if (user != null)
                {
                    // Получаем название роли
                    string roleSql = "SELECT name FROM \"KiryakovaPRB\".roles WHERE id = @rolesId";
                    var roleParam = new NpgsqlParameter("@rolesId", user.RolesId);
                    string roleName = await System.Threading.Tasks.Task.Run(() => Entity.StringExecute(roleSql, roleParam));
                    // Сохраняем в App
                    App.CurrentUser = user;
                    App.CurrentUserRole = roleName;
                    MessageBox.Show(
                        $"Добро пожаловать, {user.FullName}!\nРоль: {roleName}",
                        "Успешный вход",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    LoginSuccess?.Invoke(user);
                    NavigationService?.Navigate(new DashboardPage());
                }
                else
                {
                    MessageBox.Show("Неверный логин или пароль", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                btnPassword.IsEnabled = true;
                btnPassword.Content = "Войти";
            }
        }
        private void btnRegister_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new RegisterPage());
        }
    }
}