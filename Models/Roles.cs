using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Справочник ролей пользователей системы (администратор, оператор, аудитор).
    /// </summary>
    [Table("roles", Schema = "KiryakovaPRB")]
    public class Roles
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>Наименование роли (Admin, Operator, Auditor).</summary>
        [Column("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Описание прав и обязанностей роли.</summary>
        [Column("description")]
        public string? Description { get; set; }
    }
}