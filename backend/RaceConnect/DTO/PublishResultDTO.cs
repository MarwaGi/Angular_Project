using System.ComponentModel.DataAnnotations;

namespace RaceConnect.DTO
{
    public class PublishResultDTO
    {
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue)]
        public int FinishTime { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Rank { get; set; }

        [StringLength(50)]
        public string? Category { get; set; }
    }
}
