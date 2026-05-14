using Consent_Manager.Infrastructure;
using Consent_Manager.Models;
using Consent_Manager.Pages;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace Consent_Manager
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private Users? _currentUser;
        private string _currentUserRole = string.Empty;

        // Словарь соответствия названия пункта меню и страницы
        private readonly Dictionary<string, Func<Page>> _pageNavigations;

        public MainWindow()
        {
            InitializeComponent();

            // Инициализация навигационного словаря
            _pageNavigations = new Dictionary<string, Func<Page>>
            {
                ["Дашборд"] = () => new DashboardPage(),
                ["Субъекты ПДн"] = () => new DataSubjectsPage(),
                ["Регистрация согласия"] = () => new RegisterConsentPage(),
                ["Отзыв согласия"] = () => new RevokeConsentPage(),
                ["Журнал аудита"] = () => new AuditLogPage(),
                ["Отчёты"] = () => new ReportsPage(),
                ["Цели обработки"] = () => new ProcessingPurposesPage(),
                ["Категории данных"] = () => new DataCategoriesPage(),
                ["Шаблоны согласий"] = () => new ConsentTemplatesPage(),
                ["Пользователи"] = () => new UsersPage(),
                ["Уничтожение согласий"] = () => new DestructionPage(),
                ["Профиль"] = () => new ProfilePage()
            };

            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            _currentUser = App.CurrentUser;
            _currentUserRole = App.CurrentUserRole;

            if (_currentUser == null || !App.IsAuthenticated)
            {
                // Нет авторизованного пользователя — показываем страницу входа
                var loginPage = new LoginPages();
                loginPage.LoginSuccess += OnLoginSuccess;
                frmContent.Navigate(loginPage);
                lblPageTitle.Content = "Авторизация";
                return;
            }

            // Пользователь уже авторизован
            UpdateUserInterface();
            BuildMenu();
            NavigateTo("Дашборд");
        }

        private void OnLoginSuccess(Users user)
        {
            _currentUser = user;
            _currentUserRole = App.CurrentUserRole;

            UpdateUserInterface();
            BuildMenu();
            NavigateTo("Дашборд");
        }

        private void UpdateUserInterface()
        {
            if (_currentUser != null)
            {
                // Обновляем карточку пользователя
                lblUserFullName.Content = _currentUser.FullName.Length > 25
                    ? _currentUser.FullName.Substring(0, 25) + "..."
                    : _currentUser.FullName;

                // Определяем отображаемое название роли
                string roleDisplay = _currentUserRole switch
                {
                    "Admin" => "Администратор",
                    "Operator" => "Оператор",
                    "Auditor" => "Аудитор",
                    _ => _currentUserRole
                };
                lblUserRole.Content = roleDisplay;
                lblRoleIndicator.Text = roleDisplay;

                // Меняем цвет индикатора роли
                if (_currentUserRole == "Admin")
                {
                    lblRoleIndicator.Foreground = System.Windows.Media.Brushes.DarkRed;
                    lblUserRole.Foreground = System.Windows.Media.Brushes.Gold;
                }
                else if (_currentUserRole == "Operator")
                {
                    lblRoleIndicator.Foreground = System.Windows.Media.Brushes.Green;
                    lblUserRole.Foreground = System.Windows.Media.Brushes.LightGreen;
                }
                else
                {
                    lblRoleIndicator.Foreground = System.Windows.Media.Brushes.Gray;
                    lblUserRole.Foreground = System.Windows.Media.Brushes.LightBlue;
                }
            }
        }

        private void BuildMenu()
        {
            spMenuItems.Children.Clear();

            var menuItems = GetMenuItemsByRole();

            foreach (var item in menuItems)
            {
                var button = CreateNavButton(item.Key, item.Value);
                spMenuItems.Children.Add(button);
            }
        }

        private List<KeyValuePair<string, string>> GetMenuItemsByRole()
        {
            var items = new List<KeyValuePair<string, string>>();

            // Базовые пункты для всех ролей
            items.Add(new KeyValuePair<string, string>("Дашборд", "📊"));
            items.Add(new KeyValuePair<string, string>("Субъекты ПДн", "👥"));

            // Операторы и администраторы могут регистрировать и отзывать согласия
            if (_currentUserRole == "Operator" || _currentUserRole == "Admin")
            {
                items.Add(new KeyValuePair<string, string>("Регистрация согласия", "📝"));
                items.Add(new KeyValuePair<string, string>("Отзыв согласия", "❌"));
            }

            // Аудиторы и администраторы видят аудит
            if (_currentUserRole == "Auditor" || _currentUserRole == "Admin")
            {
                items.Add(new KeyValuePair<string, string>("Журнал аудита", "📋"));
            }

            // Отчёты видят все
            items.Add(new KeyValuePair<string, string>("Отчёты", "📈"));

            // Только администратор
            if (_currentUserRole == "Admin")
            {
                items.Add(new KeyValuePair<string, string>("Цели обработки", "🎯"));
                items.Add(new KeyValuePair<string, string>("Категории данных", "🏷️"));
                items.Add(new KeyValuePair<string, string>("Шаблоны согласий", "📄"));
                items.Add(new KeyValuePair<string, string>("Пользователи", "👨‍💼"));
                items.Add(new KeyValuePair<string, string>("Уничтожение согласий", "🗑️"));
            }

            // Профиль видят все
            items.Add(new KeyValuePair<string, string>("Профиль", "⚙️"));

            return items;
        }

        private Button CreateNavButton(string pageName, string icon)
        {
            var button = new Button
            {
                Tag = pageName,
                Style = (Style)FindResource("NavButton")
            };

            var stackPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(15, 0, 15, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            var iconText = new TextBlock
            {
                Text = icon,
                FontSize = 18,
                Margin = new Thickness(0, 0, 15, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            var label = new Label
            {
                Content = pageName,
                VerticalAlignment = VerticalAlignment.Center,
                FontSize = 14,
                Foreground = System.Windows.Media.Brushes.White
            };

            stackPanel.Children.Add(iconText);
            stackPanel.Children.Add(label);
            button.Content = stackPanel;

            button.Click += (s, e) => NavigateTo(pageName);

            return button;
        }

        private void NavigateTo(string pageName)
        {
            if (_pageNavigations.TryGetValue(pageName, out var pageFactory))
            {
                try
                {
                    var page = pageFactory();
                    frmContent.Navigate(page);
                    lblPageTitle.Content = pageName;

                    // Обновляем активную кнопку
                    UpdateActiveButton(pageName);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка открытия страницы: {ex.Message}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                MessageBox.Show($"Страница '{pageName}' не найдена",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void UpdateActiveButton(string activePageName)
        {
            foreach (Button child in spMenuItems.Children)
            {
                if (child.Tag?.ToString() == activePageName)
                {
                    child.Style = (Style)FindResource("NavButtonActive");
                }
                else
                {
                    child.Style = (Style)FindResource("NavButton");
                }
            }
        }

        private void btnLogout_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show("Вы уверены, что хотите выйти из системы?",
                "Выход", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                App.CurrentUser = null;
                App.CurrentUserRole = string.Empty;

                spMenuItems.Children.Clear();

                // Очищаем Frame и навигацию
                frmContent.Content = null;
                frmContent.NavigationService.RemoveBackEntry();

                var loginPage = new LoginPages();
                loginPage.LoginSuccess += OnLoginSuccess;
                frmContent.Navigate(loginPage);
                lblPageTitle.Content = "Авторизация";
            }
        }
    }
}
