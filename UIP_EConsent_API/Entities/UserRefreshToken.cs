using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.Entities
{
    public class UserRefreshToken
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public string UserName { get; set; }
        public bool IsActive { get; set; } = true;
        [Required]
        public string RefreshToken { get; set; }
    }
}
