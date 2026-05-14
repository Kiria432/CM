using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Уведомления об истечении сроков согласий (для фоновых задач).
    /// </summary>
    [Table("notification", Schema = "KiryakovaPRB")]
    public class Notification
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>ID согласия, которое истекает.</summary>
        [Column("consent_id")]
        public int? ConsentId { get; set; }

        /// <summary>Дата, когда должно быть отправлено уведомление.</summary>
        [Column("notification_date")]
        public DateOnly NotificationDate { get; set; }

        /// <summary>Тип уведомления: expiring_soon, expired.</summary>
        [Column("notification_type")]
        public string? NotificationType { get; set; }

        /// <summary>ID пользователя (оператора), кому отправлено уведомление.</summary>
        [Column("sent_to")]
        public int? SentTo { get; set; }

        /// <summary>Флаг отправки (true - отправлено).</summary>
        [Column("is_sent")]
        public bool IsSent { get; set; } = false;

        /// <summary>Дата и время фактической отправки.</summary>
        [Column("sent_at")]
        public DateTime? SentAt { get; set; }
    }
}