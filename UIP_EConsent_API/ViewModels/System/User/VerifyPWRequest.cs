using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.ViewModels.System.User
{
    public class VerifyPWRequest
    {
        public string Email { get; set; }
        public string VerifyCode { get; set; }

    }
}
