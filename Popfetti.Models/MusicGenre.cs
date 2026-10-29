using System.ComponentModel.DataAnnotations;
// Author: MengZe Yan (Storefront UI & Catalog Specialist)
namespace Popfetti.Models
{
    public class MusicGenre
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string GenreName { get; set; } = string.Empty;

        public string Name => GenreName;

        public int SortOrder { get; set; } = 0;
    }
}
