using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Цели обработки персональных данных (кадровый учёт, маркетинговые рассылки и т.д.).
    /// Настраиваются администратором.
    /// </summary>
    [Table("processing_purpose", Schema = "KiryakovaPRB")]
    public class ProcessingPurpose
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>Короткий код цели (например, "hr", "marketing").</summary>
        [Column("code")]
        public string Code { get; set; } = string.Empty;

        /// <summary>Полное наименование цели.</summary>
        [Column("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Правовое основание обработки (статья ФЗ-152, договор и т.д.).</summary>
        [Column("legal_basis")]
        public string? LegalBasis { get; set; }

        /// <summary>Срок хранения данных по умолчанию (в днях).</summary>
        [Column("default_retention_days")]
        public int? DefaultRetentionDays { get; set; }

        /// <summary>Активна ли цель (false - не используется).</summary>
        [Column("is_active")]
        public bool IsActive { get; set; } = true;

        /// <summary>ID пользователя, создавшего запись.</summary>
        [Column("created_by")]
        public int? CreatedBy { get; set; }

        /// <summary>Дата создания записи.</summary>
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}