using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Основная таблица "Согласие". Хранит информацию о полученном согласии субъекта.
    /// Полный жизненный цикл: активное, отозванное, истекшее, уничтоженное.
    /// </summary>
    [Table("consent", Schema = "KiryakovaPRB")]
    public class Consent
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>ID субъекта ПДн (ссылка на data_subject).</summary>
        [Column("subject_id")]
        public int SubjectId { get; set; }

        /// <summary>ID цели обработки (ссылка на processing_purpose).</summary>
        [Column("purpose_id")]
        public int PurposeId { get; set; }

        /// <summary>ID версии шаблона согласия (ссылка на consent_template).</summary>
        [Column("template_id")]
        public int? TemplateId { get; set; }

        /// <summary>Дата получения согласия.</summary>
        [Column("consent_date")]
        public DateOnly ConsentDate { get; set; }

        /// <summary>Время получения согласия (опционально).</summary>
        [Column("consent_time")]
        public TimeOnly? ConsentTime { get; set; }

        /// <summary>Способ получения: бумажный носитель, УКЭП, отметка на сайте.</summary>
        [Column("acquisition_method")]
        public string AcquisitionMethod { get; set; } = string.Empty;

        /// <summary>Дата окончания срока действия (если не бессрочно).</summary>
        [Column("expiration_date")]
        public DateOnly? ExpirationDate { get; set; }

        /// <summary>Признак бессрочного согласия (true - бессрочно).</summary>
        [Column("is_indefinite")]
        public bool IsIndefinite { get; set; } = false;

        /// <summary>Статус: active, revoked, expired.</summary>
        [Column("status")]
        public string Status { get; set; } = "active";

        /// <summary>Дата отзыва согласия (если отозвано).</summary>
        [Column("revocation_date")]
        public DateOnly? RevocationDate { get; set; }

        /// <summary>Причина отзыва (со слов субъекта).</summary>
        [Column("revocation_reason")]
        public string? RevocationReason { get; set; }

        /// <summary>Внутренний комментарий оператора об отзыве.</summary>
        [Column("revocation_comment")]
        public string? RevocationComment { get; set; }

        /// <summary>Путь к файлу скана бумажного согласия.</summary>
        [Column("scanned_document_path")]
        public string? ScannedDocumentPath { get; set; }

        /// <summary>ID пользователя, зарегистрировавшего согласие.</summary>
        [Column("created_by")]
        public int? CreatedBy { get; set; }

        /// <summary>Дата и время создания записи.</summary>
        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        /// <summary>Дата и время последнего изменения.</summary>
        [Column("updated_at")]
        public DateTime? UpdatedAt { get; set; }

        /// <summary>Дата уничтожения (через 3 года после отзыва/истечения).</summary>
        [Column("destruction_date")]
        public DateOnly? DestructionDate { get; set; }

        /// <summary>ID акта уничтожения (ссылка на destruction_act).</summary>
        [Column("destruction_act_id")]
        public int? DestructionActId { get; set; }
    }
}