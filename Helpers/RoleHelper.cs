using Consent_Manager.Models;

namespace Consent_Manager.Helpers
{
    /// <summary>
    /// Вспомогательный класс для работы с ролями пользователей.
    /// Предоставляет константы ролей и методы проверки прав доступа.
    /// </summary>
    public static class RoleHelper
    {
        // Константы имён ролей (должны совпадать со значениями в таблице roles БД)
        public const string Admin = "Admin";
        public const string Operator = "Operator";
        public const string Auditor = "Auditor";

        // Свойства, проверяющие роль текущего пользователя (App.CurrentUserRole)
        public static bool IsAdmin => App.CurrentUserRole == Admin;
        public static bool IsOperator => App.CurrentUserRole == Operator;
        public static bool IsAuditor => App.CurrentUserRole == Auditor;

        // Права доступа на основе роли
        public static bool CanEdit => IsAdmin || IsOperator;       // редактирование доступно админу и оператору
        public static bool CanDelete => IsAdmin;                  // удаление – только админ
        public static bool CanManageUsers => IsAdmin;             // управление пользователями – админ
        public static bool CanManageReferences => IsAdmin;        // управление справочниками (цели, категории) – админ
        public static bool CanViewOnly => IsAuditor;              // аудитор – только чтение

        /// <summary>
        /// Возвращает локализованное отображаемое имя роли.
        /// </summary>
        /// <param name="role">Имя роли (Admin, Operator, Auditor)</param>
        /// <returns>Русское название роли</returns>
        public static string GetRoleDisplayName(string role)
        {
            return role switch
            {
                Admin => "Администратор",
                Operator => "Оператор",
                Auditor => "Аудитор",
                _ => role
            };
        }
    }
}