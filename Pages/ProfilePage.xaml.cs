using System;
using System.Windows;
using System.Windows.Controls;
using Consent_Manager.Helpers;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class ProfilePage : Page
    {
        public ProfilePage()
        {
            InitializeComponent();
            Loaded += ProfilePage_Loaded;
        }

        private async void ProfilePage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadUserProfile();
        }

        private async System.Threading.Tasks.Task LoadUserProfile()
        {
            try
            {
                if (App.CurrentUser == null)
                {
                    MessageBox.Show("Данные пользователя не найдены. Пожалуйста, войдите заново.", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    NavigationService?.Navigate(new LoginPages());
                    return;
                }

                // Загружаем актуальные данные пользователя из БД используя DataTable, чтобы избежать проблем с маппингом
                string sql = "SELECT id, login, full_name, email, roles_id, is_active, created_at FROM \"KiryakovaPRB\".users WHERE id = @id";
                var param = new NpgsqlParameter("@id", App.CurrentUser.Id);
                var dt = await Entity.GetDataTableAsync(sql, param);

                if (dt.Rows.Count > 0)
                {
                    var row = dt.Rows[0];
                    var user = new Users
                    {
                        Id = Convert.ToInt32(row["id"]),
                        Login = row["login"]?.ToString() ?? "",
                        FullName = row["full_name"]?.ToString() ?? "",
                        Email = row["email"]?.ToString() ?? "",
                        RolesId = Convert.ToInt32(row["roles_id"]),
                        IsActive = Convert.ToBoolean(row["is_active"]),
                        CreatedAt = Convert.ToDateTime(row["created_at"])
                    };
                    App.CurrentUser = user;
                    lblLogin.Text = user.Login;
                    lblFullName.Text = user.FullName;
                    lblEmail.Text = user.Email;

                    // Загружаем название роли
                    string roleSql = "SELECT name FROM \"KiryakovaPRB\".roles WHERE id = @roleId";
                    var roleParam = new NpgsqlParameter("@roleId", user.RolesId);
                    string roleName = await Entity.StringExecuteAsync(roleSql, roleParam);
                    App.CurrentUserRole = roleName;
                    lblRole.Text = RoleHelper.GetRoleDisplayName(roleName);
                }
                else
                {
                    lblLogin.Text = "—";
                    lblFullName.Text = "—";
                    lblEmail.Text = "—";
                    lblRole.Text = "—";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки профиля: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnChangePassword_Click(object sender, RoutedEventArgs e)
        {
            string currentPassword = psbCurrentPassword.Password;
            string newPassword = psbNewPassword.Password;
            string confirmPassword = psbConfirmPassword.Password;

            // Очистка сообщений
            lblError.Visibility = Visibility.Collapsed;
            lblSuccess.Visibility = Visibility.Collapsed;

            // Валидация
            if (string.IsNullOrWhiteSpace(currentPassword))
            {
                ShowError("Введите текущий пароль");
                return;
            }
            if (string.IsNullOrWhiteSpace(newPassword))
            {
                ShowError("Введите новый пароль");
                return;
            }
            if (newPassword.Length < 6)
            {
                ShowError("Новый пароль должен содержать не менее 6 символов");
                return;
            }
            if (newPassword != confirmPassword)
            {
                ShowError("Новый пароль и подтверждение не совпадают");
                return;
            }
            if (currentPassword == newPassword)
            {
                ShowError("Новый пароль должен отличаться от текущего");
                return;
            }

            btnChangePassword.IsEnabled = false;
            btnChangePassword.Content = "Проверка...";

            try
            {
                // Проверяем текущий пароль
                string checkSql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".users WHERE id = @id AND password = @password";
                var checkParams = new[]
                {
                    new NpgsqlParameter("@id", App.CurrentUser!.Id),
                    new NpgsqlParameter("@password", currentPassword)
                };
                long isValid = await Entity.NumExecuteAsync(checkSql, checkParams);

                if (isValid == 0)
                {
                    ShowError("Неверный текущий пароль");
                    return;
                }

                // Меняем пароль
                string updateSql = "UPDATE \"KiryakovaPRB\".users SET password = @newPassword WHERE id = @id";
                var updateParams = new[]
                {
                    new NpgsqlParameter("@id", App.CurrentUser.Id),
                    new NpgsqlParameter("@newPassword", newPassword)
                };
                int rows = await Entity.ExecuteNonQueryAsync(updateSql, updateParams);

                if (rows > 0)
                {
                    ShowSuccess("Пароль успешно изменён!");
                    psbCurrentPassword.Password = "";
                    psbNewPassword.Password = "";
                    psbConfirmPassword.Password = "";
                }
                else
                {
                    ShowError("Ошибка при изменении пароля");
                }
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка: {ex.Message}");
            }
            finally
            {
                btnChangePassword.IsEnabled = true;
                btnChangePassword.Content = "Сменить пароль";
            }
        }

        private async void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadUserProfile();
            ShowSuccess("Данные обновлены");
        }

        private void ShowError(string message)
        {
            lblError.Text = message;
            lblError.Visibility = Visibility.Visible;
            lblSuccess.Visibility = Visibility.Collapsed;
        }

        private void ShowSuccess(string message)
        {
            lblSuccess.Text = message;
            lblSuccess.Visibility = Visibility.Visible;
            lblError.Visibility = Visibility.Collapsed;
        }
    }
}