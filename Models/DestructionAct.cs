using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Акт уничтожения согласий (по Приказу Росархива №236).
    /// Фиксирует факт уничтожения документов с истекшим сроком хранения.
    /// </summary>
    [Table("destruction_act", Schema = "KiryakovaPRB")]
    public class DestructionAct
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>Уникальный номер акта.</summary>
        [Column("number")]
        public string Number { get; set; } = string.Empty;

        /// <summary>Дата составления акта.</summary>
        [Column("date")]
        public DateOnly Date { get; set; }

        /// <summary>Описание уничтоженных документов.</summary>
        [Column("description")]
        public string? Description { get; set; }

        /// <summary>ID пользователя, составившего акт.</summary>
        [Column("created_by")]
        public int? CreatedBy { get; set; }

        /// <summary>Дата создания записи в системе.</summary>
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}