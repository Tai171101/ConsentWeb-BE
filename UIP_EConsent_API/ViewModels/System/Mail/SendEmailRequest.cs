using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.ViewModels.System.User
{
    public class SendEmailRequest
    {
        public string Receivers { get; set; }
        public string Title { get; set; }
        public string Content { get; set; }

        
    }
}
