using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.ViewModels.System.User
{
    public class ResetPasswordResponse
    {
        public bool IsUserExsist { get; set; }
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
    }
}
