using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http;
using UIP_EConsent_API.Repositories.Mails;
using UIP_EConsent_API.Repositories.Tokens;
using UIP_EConsent_API.Repositories.Users;
using UIP_EConsent_API.ViewModels.System.User;

namespace UIP_EConsent_API.Controllers
{
    // Controller disabled
    /*[Route("api/v1/[controller]")]
    [ApiController]
    [Authorize]
    public class MailController : ControllerBase
    {
        private readonly IMailRepository _mailRepository;
        public MailController(IMailRepository mailRepository) // Modify this line
        {
            _mailRepository = mailRepository;
        }

        [HttpPost("mail")]
        //https://localhost:5001/api/v1/Mail/mail
        public async Task<IActionResult> SendEmailAsync([FromBody] SendEmailRequest model)
        {
            var result = await _mailRepository.SendEmailAsync(model.Receivers, model.Title, model.Content);
            return Ok(result);
        }
    }*/
}
