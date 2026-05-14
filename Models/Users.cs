using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Пользователи системы (сотрудники оператора).
    /// </summary>
    [Table("users", Schema = "KiryakovaPRB")]
    public class Users
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>Логин для входа в систему.</summary>
        [Column("login")]
        public string Login { get; set; } = string.Empty;

        /// <summary>Пароль (в реальном приложении должен храниться в хэшированном виде).</summary>
        [Column("password")]
        public string Password { get; set; } = string.Empty;

        /// <summary>Полное имя пользователя (Фамилия Имя Отчество).</summary>
        [Column("full_name")]
        public string FullName { get; set; } = string.Empty;

        /// <summary>Адрес электронной почты для уведомлений.</summary>
        [Column("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>ID роли пользователя (внешний ключ к таблице roles).</summary>
        [Column("roles_id")]
        public int RolesId { get; set; }

        /// <summary>Флаг активности учётной записи.</summary>
        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>Дата и время создания учётной записи.</summary>
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}