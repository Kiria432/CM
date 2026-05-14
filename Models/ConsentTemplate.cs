using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Шаблоны согласий (история версий для каждой цели обработки).
    /// </summary>
    [Table("consent_template", Schema = "KiryakovaPRB")]
    public class ConsentTemplate
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>ID цели обработки, к которой относится шаблон.</summary>
        [Column("purpose_id")]
        public int PurposeId { get; set; }

        /// <summary>Номер версии (например, "1.0", "2.0").</summary>
        [Column("version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>Полный текст согласия с обязательными реквизитами.</summary>
        [Column("text")]
        public string Text { get; set; } = string.Empty;

        /// <summary>Признак текущей активной версии для данной цели.</summary>
        [Column("is_current")]
        public bool IsCurrent { get; set; } = false;

        /// <summary>Дата создания версии.</summary>
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}