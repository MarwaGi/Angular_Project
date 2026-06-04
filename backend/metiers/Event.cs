using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace metiers
{
    public class Event
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string? Title { get; set; }

        public string? Description { get; set; }

        [StringLength(50)]
        public string? Type { get; set; }

        public DateTime DateTime { get; set; }
        public string? Location { get; set; }
        public decimal DistanceKm { get; set; }

        public string? OrganizerId { get; set; }

        [ForeignKey("OrganizerId")]
        public User? Organizer { get; set; }
        public string? Poster { get; set; }
    }
}
