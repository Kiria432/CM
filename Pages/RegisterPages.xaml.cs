using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Consent_Manager.Infrastructure;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class RegisterPage : Page
    {
        public RegisterPage()
        {
            InitializeComponent();
        }
        private async void btnRegister_Click(object sender, RoutedEventArgs e)
        {
            txbError.Text = "";
            string fullName = txbFullName.Text.Trim();
            string login = txbLogin.Text.Trim();
            string email = txbEmail.Text.Trim();
            string password = psbPassword.Password;
            string confirmPassword = psbConfirmPassword.Password;
            // Валидация
            if (string.IsNullOrWhiteSpace(fullName))
            {
                txbError.Text = "Введите ФИО";
                txbFullName.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(login))
            {
                txbError.Text = "Введите логин";
                txbLogin.Focus();
                return;
            }
            if (string.IsNullOrWhiteSpace(email))
            {
                txbError.Text = "Введите email";
                txbEmail.Focus();
                return;
            }
            if (!IsValidEmail(email))
            {
                txbError.Text = "Введите корректный email";
                txbEmail.Focus();
                return;
            }
            if (password.Length < 6)
            {
                txbError.Text = "Пароль должен содержать не менее 6 символов";
                psbPassword.Focus();
                return;
            }
            if (password != confirmPassword)
            {
                txbError.Text = "Пароли не совпадают";
                psbConfirmPassword.Focus();
                return;
            }
            btnRegister.IsEnabled = false;
            btnRegister.Content = "Регистрация...";
            try
            {
                // Проверка существования логина
                string checkLoginSql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".users WHERE login = @login";
                var loginParam = new NpgsqlParameter("@login", login);
                long loginCount = await System.Threading.Tasks.Task.Run(() => Entity.NumExecute(checkLoginSql, loginParam));
                if (loginCount > 0)
                {
                    txbError.Text = "Пользователь с таким логином уже существует";
                    return;
                }
                // Проверка существования email
                string checkEmailSql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".users WHERE email = @email";
                var emailParam = new NpgsqlParameter("@email", email);
                long emailCount = await System.Threading.Tasks.Task.Run(() => Entity.NumExecute(checkEmailSql, emailParam));
                if (emailCount > 0)
                {
                    txbError.Text = "Пользователь с таким email уже существует";
                    return;
                }
                // Регистрация
                string insertSql = @"
                    INSERT INTO ""KiryakovaPRB"".users (login, password, full_name, email, roles_id, is_active, created_at)
                    VALUES (@login, @password, @fullName, @email, 3, true, CURRENT_TIMESTAMP)";
                var parameters = new[]
                {
                    new NpgsqlParameter("@login", login),
                    new NpgsqlParameter("@password", password),
                    new NpgsqlParameter("@fullName", fullName),
                    new NpgsqlParameter("@email", email)
                };
                int result = await System.Threading.Tasks.Task.Run(() => Entity.ExecuteNonQuery(insertSql, parameters));
                if (result > 0)
                {
                    MessageBox.Show(
                        $"Пользователь {login} успешно зарегистрирован!\nРоль: Аудитор",
                        "Регистрация завершена",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                    NavigationService?.Navigate(new LoginPages());
                }
                else
                {
                    txbError.Text = "Ошибка при регистрации";
                }
            }
            catch (Exception ex)
            {
                txbError.Text = $"Ошибка: {ex.Message}";
            }
            finally
            {
                btnRegister.IsEnabled = true;
                btnRegister.Content = "Зарегистрироваться";
            }
        }
        private void btnBackToLogin_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new LoginPages());
        }
        private bool IsValidEmail(string email)
        {
            try
            {
                var regex = new Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
                return regex.IsMatch(email);
            }
            catch
            {
                return false;
            }
        }
    }
}