using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Consent_Manager.Models
{
    /// <summary>
    /// Связь "Цель обработки" <-> "Категории данных" (многие ко многим).
    /// Определяет, какие категории данных могут обрабатываться для каждой цели.
    /// </summary>
    [Table("purpose_data_category", Schema = "KiryakovaPRB")]
    public class PurposeDataCategory
    {
        [Key]
        [Column("purpose_id")]
        public int PurposeId { get; set; }

        [Key]
        [Column("category_id")]
        public int CategoryId { get; set; }
    }
}