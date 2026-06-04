using System.ComponentModel.DataAnnotations;

namespace RaceConnect.DTO
{
    public class UpdateResultDTO
    {
        [Range(1, int.MaxValue, ErrorMessage = "Finish time must be positive")]
        public int? FinishTime { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Rank must be positive")]
        public int? Rank { get; set; }

        [StringLength(50)]
        public string? Category { get; set; }
    }
}