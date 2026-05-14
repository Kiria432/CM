using Consent_Manager.Models;
using System.Configuration;
using System.Data;
using System.Windows;

namespace Consent_Manager
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        // Текущий авторизованный пользователь
        public static Users? CurrentUser { get; set; }

        // Название роли текущего пользователя
        public static string CurrentUserRole { get; set; } = string.Empty;

        // Флаг авторизации
        public static bool IsAuthenticated => CurrentUser != null;
    }
}
