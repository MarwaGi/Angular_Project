namespace RaceConnect.DTO
{
    public class AdminManageResultDTO
    {
        public int? ResultId { get; set; }

        public string UserId { get; set; } = "";
        public string FullName { get; set; } = "";
        public int BibNumber { get; set; }

        public int? FinishTime { get; set; }
        public int? Rank { get; set; }
        public string? Category { get; set; }
    }
}
