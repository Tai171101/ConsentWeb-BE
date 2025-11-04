using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.ViewModels.System.User
{
    public class RegisterRequest
    {
        public string UserName { get; set; }

        [DataType(DataType.Password)]
        public string Password { get; set; }
        
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; }
        public bool IsActive { get; set; } = true;
        public string? Role { get; set; }
        public string? RefID { get; set; }
    }
}
