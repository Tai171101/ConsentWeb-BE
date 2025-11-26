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
        public async Task<string> SendEmailSMTPAsync(string receivers, string title, string content)
        {
            try
            {
                // Cấu hình SMTP (dùng biến môi trường hoặc appsettings)
                var smtpServer = Environment.GetEnvironmentVariable("SMTP_Server") ?? "smtp.office365.com";
                var smtpPort = int.TryParse(Environment.GetEnvironmentVariable("SMTP_Port"), out var port) ? port : 587;
                var smtpUser = Environment.GetEnvironmentVariable("SMTP_User") ?? "no-reply@yourdomain.com";
                var smtpPass = Environment.GetEnvironmentVariable("SMTP_Pass") ?? "your-app-password";

                using (var smtpClient = new SmtpClient(smtpServer, smtpPort))
                {
                    smtpClient.EnableSsl = true;
                    smtpClient.DeliveryMethod = SmtpDeliveryMethod.Network;
                    smtpClient.UseDefaultCredentials = false;
                    smtpClient.Credentials = new NetworkCredential(smtpUser, smtpPass);

                    // Tạo nội dung mail
                    var mail = new MailMessage
                    {
                        From = new MailAddress(smtpUser, "Hệ thống tự động"),
                        Subject = title,
                        Body = content,
                        IsBodyHtml = true,
                        BodyEncoding = Encoding.UTF8,
                        SubjectEncoding = Encoding.UTF8
                    };

                    // Nhiều người nhận (phân tách bằng , hoặc ;)
                    foreach (var email in receivers.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        mail.To.Add(email.Trim());
                    }

                    await smtpClient.SendMailAsync(mail);
                }

                return "OK";
            }
            catch (SmtpException smtpEx)
            {
                Console.WriteLine($"SMTP Error: {smtpEx.Message}");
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
