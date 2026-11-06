using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Popfetti.Models
{
    // ★ Jin Jiayi Core Contribution:
    // Represents a promotional banner displayed on the website.
    // Stores banner content, image information, linked vinyl product,
    // activation status, and display order.
    public class SysBanner
    {   
        // Unique primary key for the banner record.
        [Key]
        public int Id { get; set; }
        // Required banner heading with a maximum length of 100 characters.
        [Required]
        [MaxLength(100)]
        
        public string Title { get; set; } = string.Empty;
        [MaxLength(100)]
        // Optional secondary heading displayed below the main banner title.
        public string? Subtitle { get; set; }

        // Optional descriptive text providing additional banner information.
        public string? Description { get; set; }
        // Required banner image URL with a maximum length of 500 characters.
        [Required]
        [MaxLength(500)]
        public string ImageUrl { get; set; } = string.Empty;
        // Optional call-to-action button label with a default value of "Pre Order Now".
        [MaxLength(50)]
        public string? BtnText { get; set; } = "Pre Order Now";
        // Optional foreign key linking the banner to a vinyl product.
        public long? VinylId { get; set; }
        // Navigation property for the associated vinyl product.
        [ForeignKey("VinylId")]
        public virtual MusicVinyl? Vinyl { get; set; }
        // Determines whether the banner is enabled and eligible for display.
        public bool IsActive { get; set; } = true;
        // Controls the banner's display priority; lower values can be displayed first.
        public int SortOrder { get; set; } = 0;
    }
}
