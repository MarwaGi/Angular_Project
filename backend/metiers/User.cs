using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace metiers
{
    public class User : IdentityUser
    {
        [StringLength(150)]
        public string? FullName { get; set; }

        [StringLength(50)]
        public string? Role { get; set; }

        public string? Photo { get; set; }
    }
}
