using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Связь "Согласие" <-> "Категории данных" (многие ко многим).
    /// Определяет, какие именно категории данных разрешены в рамках конкретного согласия.
    /// </summary>
    [Table("consent_data_category", Schema = "KiryakovaPRB")]
    public class ConsentDataCategory
    {
        [Key]
        [Column("consent_id")]
        public int ConsentId { get; set; }

        [Key]
        [Column("category_id")]
        public int CategoryId { get; set; }
    }
}