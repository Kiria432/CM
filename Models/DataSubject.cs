using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Субъект персональных данных (физическое лицо).
    /// Содержит все необходимые реквизиты для оформления согласия.
    /// </summary>
    [Table("data_subject", Schema = "KiryakovaPRB")]
    public class DataSubject
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Column("last_name")]
        public string LastName { get; set; } = string.Empty;

        [Column("first_name")]
        public string FirstName { get; set; } = string.Empty;

        [Column("middle_name")]
        public string? MiddleName { get; set; }

        [Column("birth_date")]
        public DateTime? BirthDate { get; set; }

        [Column("passport_series")]
        public string? PassportSeries { get; set; }

        [Column("passport_number")]
        public string? PassportNumber { get; set; }

        [Column("passport_issued_by")]
        public string? PassportIssuedBy { get; set; }

        [Column("passport_issue_date")]
        public DateTime? PassportIssueDate { get; set; }

        [Column("registration_address")]
        public string? RegistrationAddress { get; set; }

        [Column("phone")]
        public string? Phone { get; set; }

        [Column("email")]
        public string? Email { get; set; }

        [Column("created_at")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Column("updated_at")]
        public DateTime? UpdatedAt { get; set; }
    }
}