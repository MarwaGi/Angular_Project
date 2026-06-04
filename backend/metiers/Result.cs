using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace metiers
{
    public class Result
    {
        [Key]
        public int Id { get; set; }

        public int EventId { get; set; }
        public string? UserId { get; set; }

        [ForeignKey("EventId")]
        public Event? Event { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        public int FinishTime { get; set; }
        public int Rank { get; set; }

        [StringLength(50)]
        public string? Category { get; set; }
    }
}
