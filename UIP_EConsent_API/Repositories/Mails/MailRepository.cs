using Newtonsoft.Json;
using System.Text;
using UIP_EConsent_API.Entities;
using UIP_EConsent_API.Repositories.Sharepoints;

namespace UIP_EConsent_API.Repositories.Mails
{
    public class MailRepository : IMailRepository
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        private readonly ISharepointRepository _sharepointHelper;

        public MailRepository(ISharepointRepository sharepointHelper, IHttpClientFactory httpClientFactory, IConfiguration configuration)
        {
            _sharepointHelper = sharepointHelper;
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
        }

        public async Task<string> SendEmailAsync(string receivers, string title, string content)
        {
            var sendMailURL = _configuration["SendMailURL"];
            var postData = new
            {
                receivers,
                title,
                content,
            };

            var httpClient = _httpClientFactory.CreateClient();
            var request = new HttpRequestMessage(HttpMethod.Post, sendMailURL)
            {
                Content = new StringContent(JsonConvert.SerializeObject(postData), Encoding.UTF8, "application/json")
            };

            var response = await httpClient.SendAsync(request);
            var responseContent = await response.Content.ReadAsStringAsync();
            var responseObject = JsonConvert.DeserializeObject<dynamic>(responseContent);

            string link = responseObject?.link;
            return link;
        }

        public async Task<EmailTemplate> GetEmailTemplateByTemplateID(string templateID)
        {
            var emailTemplate = await _sharepointHelper.GetItem<EmailTemplate>("EmailTemplate", $"filter= TemplateID eq '{templateID}'");
            return emailTemplate;
        }
    }
}
