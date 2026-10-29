using System.ComponentModel.DataAnnotations;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.Models
{
    public class MusicVinylType
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string TypeName { get; set; } = string.Empty;

        public string Name => TypeName;

        [Required]
        [MaxLength(20)]
        public string TypeCode { get; set; } = string.Empty;

        [MaxLength(255)]
        public string? Description { get; set; }

        public int SortOrder { get; set; } = 0;
    }
}
