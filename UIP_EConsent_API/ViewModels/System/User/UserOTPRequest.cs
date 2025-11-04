using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.ViewModels.System.User
{
    public class UserOTPRequest
    {
        public string VerifyCode { get; set; }
    }

}
