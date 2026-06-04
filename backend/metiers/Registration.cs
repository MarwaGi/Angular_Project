using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace metiers
{
    public class Registration
    {
        [Key]
        public int Id { get; set; }

        public int EventId { get; set; }

        public string UserId { get; set; } = "";

        public DateTime RegisteredAt { get; set; }

        public int BibNumber { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Pending"; // Pending, Confirmed, Cancelled

        // Navigation properties
        [ForeignKey("EventId")]
        public Event Event { get; set; } = null!;

        [ForeignKey("UserId")]
        public User User { get; set; } = null!;
    }
}