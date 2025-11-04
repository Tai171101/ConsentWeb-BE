using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.Entities
{
    public class User
    {
        public int Id { get; set; }
        [Required]
        public string? GPID { get; set; }
        [Required]
        public string? FirstName { get; set; }
        [Required]
        public string? LastName { get; set; }
        [Required]
        public string? FullName { get; set; }
        [Required]
        public string? Email { get; set; }
        public bool IsActive { get; set; }
        [Required]
        public string? VerifyCode { get; set; }

    }
}
