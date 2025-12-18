using Newtonsoft.Json;
using System.Net;
using System.Net.Mail;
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
            // Lấy URL Flow từ config
            var sendMailURL = Environment.GetEnvironmentVariable("SendMailURL")
                  ?? throw new InvalidOperationException("SendMailURL not set");

            // Dữ liệu POST
            var postData = new
            {
                receivers,
                title,
                content
            };

            // Tạo HttpClient
            var httpClient = _httpClientFactory.CreateClient();

            // Tạo HttpRequestMessage
            var request = new HttpRequestMessage(HttpMethod.Post, sendMailURL)
            {
                Content = new StringContent(JsonConvert.SerializeObject(postData), Encoding.UTF8, "application/json")
            };

            // --- Thêm header bảo mật ---
            // Header secret (trigger Flow dùng Trigger Condition)
            var secret = _configuration["JWT:Key"]; // hoặc config khác
            request.Headers.Add("x-my-secret", secret);

            try
            {
                var response = await httpClient.SendAsync(request);

                // Kiểm tra response
                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();
                // Deserialize JSON
                var responseObject = JsonConvert.DeserializeObject<dynamic>(responseContent);

                string link = responseObject?.link;
                return link ?? string.Empty;
            }
            catch (HttpRequestException httpEx)
            {
                Console.WriteLine($"HTTP Error: {httpEx.Message}");
                return string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected Error: {ex.Message}");
                return string.Empty;
            }
        }

        public async Task<string> SendEmailTemplateAsync(EmailTemplates emailTemplates)
        {
            // Lấy URL Flow từ config
            var sendMailURL = Environment.GetEnvironmentVariable("SendMailURL")
                  ?? throw new InvalidOperationException("SendMailURL not set");

            // Tạo HttpClient
            var httpClient = _httpClientFactory.CreateClient();

            // Tạo HttpRequestMessage
            var request = new HttpRequestMessage(HttpMethod.Post, sendMailURL)
            {
                Content = new StringContent(JsonConvert.SerializeObject(emailTemplates), Encoding.UTF8, "application/json")
            };

            // --- Thêm header bảo mật ---
            // Header secret (trigger Flow dùng Trigger Condition)
            var secret = Environment.GetEnvironmentVariable("MYKEYSETCRETUUID");
            request.Headers.Add("x-my-secret", secret);

            try
            {
                var response = await httpClient.SendAsync(request);

                // Kiểm tra response
                response.EnsureSuccessStatusCode();

                var responseContent = await response.Content.ReadAsStringAsync();
                // Deserialize JSON
                var responseObject = JsonConvert.DeserializeObject<dynamic>(responseContent);

                string link = responseObject?.link;
                return link ?? string.Empty;
            }
            catch (HttpRequestException httpEx)
            {
                Console.WriteLine($"HTTP Error: {httpEx.Message}");
                return string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected Error: {ex.Message}");
                return string.Empty;
            }
        }

        public async Task<EmailTemplates> GetEmailTemplateByTemplateID(string templateID)
        {
            var emailTemplate = await _sharepointHelper.GetItem<EmailTemplates>("ECW-EmailTemplates", $"filter=Status eq 'Active' and TemplateID eq '{templateID}'");
            return emailTemplate;
        }
    }
}
