using UIP_EConsent_API.Entities;

namespace UIP_EConsent_API.Repositories.Mails
{
    public interface IMailRepository
    {
       Task<string> SendEmailAsync(string to, string subject, string htmlContent);
       Task<EmailTemplates> GetEmailTemplateByTemplateID(string templateID);
       Task<string> SendEmailTemplateAsync(EmailTemplates emailTemplates);
    }
}
