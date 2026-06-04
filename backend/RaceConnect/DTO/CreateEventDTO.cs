using System.ComponentModel.DataAnnotations;

namespace RaceConnect.DTO
{
    public class CreateEventDTO
    {
        [Required(ErrorMessage = "Title is required")]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }

        [StringLength(50)]
        public string? Type { get; set; }  // Marathon, Semi-Marathon, 10K, etc.

        [Required(ErrorMessage = "DateTime is required")]
        public DateTime DateTime { get; set; }

        public string? Location { get; set; }

        [Required(ErrorMessage = "Distance is required")]
        [Range(0.1, 1000, ErrorMessage = "Distance must be between 0.1 and 1000 km")]
        public decimal DistanceKm { get; set; }

        public string? Poster { get; set; }  // URL ou chemin du poster
    }
}