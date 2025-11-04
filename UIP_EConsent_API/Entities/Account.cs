using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.Entities
{
    public class Account
    {
        [Key]
        public int Id { get; set; }
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public bool IsActive { get; set; }
        public string? Role { get; set; }

        public string? RefID { get; set; }
        public string? Salt { get; set; }
    }
}
