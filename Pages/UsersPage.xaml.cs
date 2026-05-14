using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Consent_Manager.Helpers;
using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Npgsql;

namespace Consent_Manager.Pages
{
    public partial class UsersPage : Page
    {
        private List<UserDisplay> _users = new();

        public UsersPage()
        {
            InitializeComponent();
            Loaded += UsersPage_Loaded;
            CheckAccess();
        }

        private void CheckAccess()
        {
            if (!RoleHelper.IsAdmin)
            {
                btnAdd.IsEnabled = false;
                btnEdit.IsEnabled = false;
                btnBlock.IsEnabled = false;
                dgUsers.IsEnabled = false;
                MessageBox.Show("Только администратор имеет доступ к управлению пользователями.", "Доступ запрещён",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private async void UsersPage_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadUsers();
        }

        private async System.Threading.Tasks.Task LoadUsers()
        {
            try
            {
                string sql = @"
                    SELECT u.id, u.login, u.full_name, u.email, u.is_active, u.created_at,
                           r.name as role_name
                    FROM ""KiryakovaPRB"".users u
                    JOIN ""KiryakovaPRB"".roles r ON u.roles_id = r.id
                    ORDER BY u.id";

                var raw = await Entity.ExecuteAsync<UserRaw>(sql);
                _users = raw.Select(u => new UserDisplay
                {
                    Id = u.Id,
                    Login = u.Login,
                    FullName = u.FullName,
                    Email = u.Email,
                    RoleName = u.RoleName,
                    IsActive = u.IsActive,
                    StatusDisplay = u.IsActive ? "Активен" : "Заблокирован",
                    CreatedAtDisplay = u.CreatedAt.ToString("dd.MM.yyyy")
                }).ToList();

                dgUsers.ItemsSource = _users;
                lblStatus.Text = $"Всего пользователей: {_users.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки пользователей: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void dgUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            bool hasSelection = dgUsers.SelectedItem != null;
            btnEdit.IsEnabled = hasSelection;
            btnBlock.IsEnabled = hasSelection;
        }

        private void btnAdd_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new UserEditDialog(null);
            dialog.Owner = Window.GetWindow(this);
            if (dialog.ShowDialog() == true)
            {
                LoadUsers(); // Обновить список
            }
        }

        private void btnEdit_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgUsers.SelectedItem as UserDisplay;
            if (selected == null) return;

            var dialog = new UserEditDialog(selected.Id);
            dialog.Owner = Window.GetWindow(this);
            if (dialog.ShowDialog() == true)
            {
                LoadUsers();
            }
        }

        private async void btnBlock_Click(object sender, RoutedEventArgs e)
        {
            var selected = dgUsers.SelectedItem as UserDisplay;
            if (selected == null) return;

            // Нельзя заблокировать самого себя
            if (selected.Id == App.CurrentUser?.Id)
            {
                MessageBox.Show("Вы не можете заблокировать собственную учетную запись.", "Предупреждение",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string newStatus = selected.IsActive ? "заблокировать" : "разблокировать";
            var result = MessageBox.Show($"Вы уверены, что хотите {newStatus} пользователя {selected.Login}?",
                "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            try
            {
                string sql = "UPDATE \"KiryakovaPRB\".users SET is_active = @isActive WHERE id = @id";
                var parameters = new[]
                {
                    new NpgsqlParameter("@isActive", !selected.IsActive),
                    new NpgsqlParameter("@id", selected.Id)
                };
                int rows = await Entity.ExecuteNonQueryAsync(sql, parameters);
                if (rows > 0)
                {
                    await LoadUsers();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void btnRefresh_Click(object sender, RoutedEventArgs e)
        {
            await LoadUsers();
        }

        // Вспомогательные классы
        private class UserRaw
        {
            public int Id { get; set; }
            public string Login { get; set; } = "";
            public string FullName { get; set; } = "";
            public string Email { get; set; } = "";
            public bool IsActive { get; set; }
            public DateTime CreatedAt { get; set; }
            public string RoleName { get; set; } = "";
        }

        public class UserDisplay
        {
            public int Id { get; set; }
            public string Login { get; set; } = "";
            public string FullName { get; set; } = "";
            public string Email { get; set; } = "";
            public string RoleName { get; set; } = "";
            public bool IsActive { get; set; }
            public string StatusDisplay { get; set; } = "";
            public string CreatedAtDisplay { get; set; } = "";
        }
    }

    // Диалоговое окно для добавления/редактирования пользователя
    public class UserEditDialog : Window
    {
        private int? _userId;
        private ComboBox cmbRole;
        private TextBox txtLogin, txtFullName, txtEmail;
        private PasswordBox txtPassword, txtConfirmPassword;
        private CheckBox chkIsActive;
        private Button btnSave, btnCancel;

        public UserEditDialog(int? userId)
        {
            _userId = userId;
            Title = userId == null ? "Добавление пользователя" : "Редактирование пользователя";
            Width = 500;
            Height = 520;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.NoResize;

            var mainPanel = new StackPanel { Margin = new Thickness(20) };

            // Логин
            mainPanel.Children.Add(new TextBlock { Text = "Логин:", Margin = new Thickness(0, 0, 0, 3), FontWeight = FontWeights.SemiBold });
            txtLogin = new TextBox { Margin = new Thickness(0, 0, 0, 15), Height = 32 };
            mainPanel.Children.Add(txtLogin);

            // ФИО
            mainPanel.Children.Add(new TextBlock { Text = "ФИО:", Margin = new Thickness(0, 0, 0, 3), FontWeight = FontWeights.SemiBold });
            txtFullName = new TextBox { Margin = new Thickness(0, 0, 0, 15), Height = 32 };
            mainPanel.Children.Add(txtFullName);

            // Email
            mainPanel.Children.Add(new TextBlock { Text = "Email:", Margin = new Thickness(0, 0, 0, 3), FontWeight = FontWeights.SemiBold });
            txtEmail = new TextBox { Margin = new Thickness(0, 0, 0, 15), Height = 32 };
            mainPanel.Children.Add(txtEmail);

            // Роль
            mainPanel.Children.Add(new TextBlock { Text = "Роль:", Margin = new Thickness(0, 0, 0, 3), FontWeight = FontWeights.SemiBold });
            cmbRole = new ComboBox { Margin = new Thickness(0, 0, 0, 15), Height = 32 };
            cmbRole.Items.Add(new ComboBoxItem { Content = "Администратор", Tag = 1 });
            cmbRole.Items.Add(new ComboBoxItem { Content = "Оператор", Tag = 2 });
            cmbRole.Items.Add(new ComboBoxItem { Content = "Аудитор", Tag = 3 });
            cmbRole.SelectedIndex = 1; // Оператор по умолчанию
            mainPanel.Children.Add(cmbRole);

            // Пароль (только для нового)
            if (userId == null)
            {
                mainPanel.Children.Add(new TextBlock { Text = "Пароль:", Margin = new Thickness(0, 0, 0, 3), FontWeight = FontWeights.SemiBold });
                txtPassword = new PasswordBox { Margin = new Thickness(0, 0, 0, 15), Height = 32 };
                mainPanel.Children.Add(txtPassword);

                mainPanel.Children.Add(new TextBlock { Text = "Подтверждение пароля:", Margin = new Thickness(0, 0, 0, 3), FontWeight = FontWeights.SemiBold });
                txtConfirmPassword = new PasswordBox { Margin = new Thickness(0, 0, 0, 15), Height = 32 };
                mainPanel.Children.Add(txtConfirmPassword);
            }

            // Активен (только для редактирования)
            if (userId != null)
            {
                chkIsActive = new CheckBox { Content = "Учётная запись активна", Margin = new Thickness(0, 0, 0, 20), IsChecked = true };
                mainPanel.Children.Add(chkIsActive);
            }

            // Кнопки
            var buttonPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 20, 0, 0) };
            btnSave = new Button { Content = "Сохранить", Width = 100, Height = 35, Margin = new Thickness(0, 0, 10, 0), Background = System.Windows.Media.Brushes.Green, Foreground = System.Windows.Media.Brushes.White };
            btnSave.Click += BtnSave_Click;
            btnCancel = new Button { Content = "Отмена", Width = 100, Height = 35 };
            btnCancel.Click += (s, e) => DialogResult = false;
            buttonPanel.Children.Add(btnSave);
            buttonPanel.Children.Add(btnCancel);
            mainPanel.Children.Add(buttonPanel);

            Content = mainPanel;

            if (userId != null)
                LoadUserData();
        }

        private async void LoadUserData()
        {
            try
            {
                string sql = "SELECT login, full_name, email, roles_id, is_active FROM \"KiryakovaPRB\".users WHERE id = @id";
                var param = new NpgsqlParameter("@id", _userId.Value);
                var dt = await Entity.GetDataTableAsync(sql, param);
                if (dt.Rows.Count > 0)
                {
                    txtLogin.Text = dt.Rows[0]["login"].ToString();
                    txtFullName.Text = dt.Rows[0]["full_name"].ToString();
                    txtEmail.Text = dt.Rows[0]["email"].ToString();
                    int roleId = Convert.ToInt32(dt.Rows[0]["roles_id"]);
                    cmbRole.SelectedIndex = roleId - 1;
                    if (chkIsActive != null)
                        chkIsActive.IsChecked = Convert.ToBoolean(dt.Rows[0]["is_active"]);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (string.IsNullOrWhiteSpace(txtLogin.Text))
            {
                MessageBox.Show("Введите логин");
                return;
            }
            if (string.IsNullOrWhiteSpace(txtFullName.Text))
            {
                MessageBox.Show("Введите ФИО");
                return;
            }
            if (string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Show("Введите Email");
                return;
            }
            if (_userId == null)
            {
                if (string.IsNullOrWhiteSpace(txtPassword.Password))
                {
                    MessageBox.Show("Введите пароль");
                    return;
                }
                if (txtPassword.Password != txtConfirmPassword.Password)
                {
                    MessageBox.Show("Пароли не совпадают");
                    return;
                }
                if (txtPassword.Password.Length < 6)
                {
                    MessageBox.Show("Пароль должен содержать не менее 6 символов");
                    return;
                }
            }

            int roleId = ((ComboBoxItem)cmbRole.SelectedItem).Tag as int? ?? 2;

            try
            {
                if (_userId == null)
                {
                    // Проверка уникальности логина
                    string checkSql = "SELECT COUNT(*) FROM \"KiryakovaPRB\".users WHERE login = @login";
                    var checkParam = new NpgsqlParameter("@login", txtLogin.Text);
                    long exists = await Entity.NumExecuteAsync(checkSql, checkParam);
                    if (exists > 0)
                    {
                        MessageBox.Show("Пользователь с таким логином уже существует");
                        return;
                    }

                    string insertSql = @"
                        INSERT INTO ""KiryakovaPRB"".users (login, password, full_name, email, roles_id, is_active, created_at)
                        VALUES (@login, @password, @fullName, @email, @roleId, true, CURRENT_TIMESTAMP)";
                    var parameters = new[]
                    {
                        new NpgsqlParameter("@login", txtLogin.Text),
                        new NpgsqlParameter("@password", txtPassword.Password),
                        new NpgsqlParameter("@fullName", txtFullName.Text),
                        new NpgsqlParameter("@email", txtEmail.Text),
                        new NpgsqlParameter("@roleId", roleId)
                    };
                    int rows = await Entity.ExecuteNonQueryAsync(insertSql, parameters);
                    if (rows > 0)
                    {
                        MessageBox.Show("Пользователь добавлен");
                        DialogResult = true;
                    }
                }
                else
                {
                    string updateSql = @"
                        UPDATE ""KiryakovaPRB"".users 
                        SET full_name = @fullName, email = @email, roles_id = @roleId, is_active = @isActive
                        WHERE id = @id";
                    var parameters = new List<NpgsqlParameter>
                    {
                        new NpgsqlParameter("@fullName", txtFullName.Text),
                        new NpgsqlParameter("@email", txtEmail.Text),
                        new NpgsqlParameter("@roleId", roleId),
                        new NpgsqlParameter("@isActive", chkIsActive?.IsChecked ?? true),
                        new NpgsqlParameter("@id", _userId.Value)
                    };
                    int rows = await Entity.ExecuteNonQueryAsync(updateSql, parameters.ToArray());
                    if (rows > 0)
                    {
                        MessageBox.Show("Данные обновлены");
                        DialogResult = true;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }
    }
}