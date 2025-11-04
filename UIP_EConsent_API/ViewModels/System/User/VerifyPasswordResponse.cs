using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.ViewModels.System.User
{
    public class VerifyPasswordResponse
    {
        public bool IsOTPValid { get; set; }
        public bool IsSuccess { get; set; }
        public string Message { get; set; }
    }
}
