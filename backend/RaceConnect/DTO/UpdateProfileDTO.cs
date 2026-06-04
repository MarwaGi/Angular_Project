using System.ComponentModel.DataAnnotations;
namespace RaceConnect.DTO
{
    public class UpdateProfileDTO
    {
        [StringLength(150)]
        public string? FullName { get; set; }

        [Phone]
        public string? PhoneNumber { get; set; }

        public string? Photo { get; set; }

        // Nouveaux champs pour le changement de mot de passe
        public string? CurrentPassword { get; set; }

        [StringLength(100, MinimumLength = 6)]
        public string? NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "Les mots de passe ne correspondent pas")]
        public string? ConfirmPassword { get; set; }
    }
}