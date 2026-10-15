using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Popfetti.Models
{
    public class MusicVinyl
    {
        [Key]
        public long Id { get; set; }

        [Required]
        public string SellerId { get; set; } = null!;

        [ForeignKey("SellerId")]
        public virtual ApplicationUser? Seller { get; set; }

        [Required]
        public int TypeId { get; set; }

        [ForeignKey("TypeId")]
        public virtual MusicVinylType? VinylType { get; set; }

        [Required]
        public int GenreId { get; set; }

        [ForeignKey("GenreId")]
        public virtual MusicGenre? Genre { get; set; }

        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [Range(0.01, 1000000.00)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Required]
        [Range(0, 100000)]
        public int Stock { get; set; } = 0;

        [MaxLength(100)]
        public string? OriginLocation { get; set; }

        [MaxLength(100)]
        public string? Composer { get; set; }

        [MaxLength(100)]
        public string? Label { get; set; }

        [MaxLength(100)]
        public string? Property { get; set; }

        [MaxLength(100)]
        public string? Artist { get; set; }

        [MaxLength(100)]
        public string? SpecialEditionTag { get; set; }

        public string? Description { get; set; }

        [MaxLength(500)]
        public string? CoverImage { get; set; }

        public string? DetailImages { get; set; } // JSON array of image URLs

        [MaxLength(500)]
        public string? PreviewAudioUrl { get; set; }

        public string? Tracklist { get; set; }

        [Required]
        [MaxLength(20)]
        public string Status { get; set; } = "Draft"; // Active, Draft, Archived

        [Required]
        [MaxLength(20)]
        public string AuditStatus { get; set; } = "Pending"; // Pending, Approved, Rejected

        [MaxLength(500)]
        public string? AuditReason { get; set; }

        public DateTime? PublishTime { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
