using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Журнал аудита (история изменений согласий).
    /// Фиксирует все события: создание, изменение, отзыв, истечение, уничтожение.
    /// </summary>
    [Table("audit_log", Schema = "KiryakovaPRB")]
    public class AuditLog
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>ID согласия, к которому относится событие (может быть null).</summary>
        [Column("consent_id")]
        public int? ConsentId { get; set; }

        /// <summary>ID субъекта ПДн (для быстрого поиска).</summary>
        [Column("subject_id")]
        public int? SubjectId { get; set; }

        /// <summary>Тип события: create, update, revoke, expire, destroy.</summary>
        [Column("event_type")]
        public string EventType { get; set; } = string.Empty;

        /// <summary>Дата и время события.</summary>
        [Column("event_timestamp")]
        public DateTime EventTimestamp { get; set; } = DateTime.Now;

        /// <summary>ID пользователя, совершившего действие.</summary>
        [Column("user_id")]
        public int? UserId { get; set; }

        /// <summary>JSON-слепок состояния записи ДО изменения.</summary>
        [Column("old_value_json")]
        public string? OldValueJson { get; set; }

        /// <summary>JSON-слепок состояния записи ПОСЛЕ изменения.</summary>
        [Column("new_value_json")]
        public string? NewValueJson { get; set; }

        /// <summary>Дополнительный комментарий к событию.</summary>
        [Column("comment")]
        public string? Comment { get; set; }
    }
}