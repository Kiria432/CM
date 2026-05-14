using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Справочник категорий персональных данных (ФИО, паспорт, телефон, email и т.д.).
    /// </summary>
    [Table("data_category", Schema = "KiryakovaPRB")]
    public class DataCategory
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        /// <summary>Наименование категории (например, "ФИО", "Паспортные данные").</summary>
        [Column("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Описание категории.</summary>
        [Column("description")]
        public string? Description { get; set; }
    }
}