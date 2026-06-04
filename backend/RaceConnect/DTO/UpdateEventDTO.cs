using System.ComponentModel.DataAnnotations;

namespace RaceConnect.DTO
{
    public class UpdateEventDTO
    {
        [StringLength(200)]
        public string? Title { get; set; }

        public string? Description { get; set; }

        [StringLength(50)]
        public string? Type { get; set; }

        public DateTime? DateTime { get; set; }

        public string? Location { get; set; }

        [Range(0.1, 1000)]
        public decimal? DistanceKm { get; set; }

        public string? Poster { get; set; }
    }
}