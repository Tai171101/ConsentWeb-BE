using UIP_EConsent_API.Entities;
using UIP_EConsent_API.ViewModels.System.User;

namespace UIP_EConsent_API.ViewModels.System.Login
{
    public class LoginRequestResponse
    {
        public Token Token { get; set; }
        public UserViewModel User { get; set; }
    }
}
