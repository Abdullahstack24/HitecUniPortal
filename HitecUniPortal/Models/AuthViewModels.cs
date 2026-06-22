using System.ComponentModel.DataAnnotations;

namespace HitecUniPortal.Models
{
    public class LoginViewModel
    {
        [Required]
        public string? UniversityIdOrEmail { get; set; }

        [Required]
        public string? Password { get; set; }

        public string? SelectedRole { get; set; }

        public bool RememberMe { get; set; }
    }
}