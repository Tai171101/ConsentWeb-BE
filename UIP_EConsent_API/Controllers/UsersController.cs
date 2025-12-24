using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using UIP_EConsent_API.Repositories.Users;
using UIP_EConsent_API.Entities;
using UIP_EConsent_API.ViewModels.System.Login;
using UIP_EConsent_API.ViewModels.System.User;
using UIP_EConsent_API.ViewModels.Common;
using UIP_EConsent_API.Extensions;
using UIP_EConsent_API.Repositories.Tokens;
using UIP_EConsent_API.Repositories.Mails;

namespace UIP_EConsent_API.Controllers
{
    // Controller disabled
    /*[Route("api/v1/[controller]")]
    [ApiController]
    [Authorize]
    public class UsersController : ControllerBase
    {
        private readonly IUserRepository _userService;
        private readonly IJWTManagerRepository _jWTManagerRepository;
        private readonly IValidator<RegisterRequest> _validator;
        private readonly IMailRepository _mailRepository;


        public UsersController(IUserRepository userService, IJWTManagerRepository jWTManagerRepository, IValidator<RegisterRequest> validator, IMailRepository mailRepository) // Modify this line
        {
            _userService = userService;
            _jWTManagerRepository = jWTManagerRepository;
            _validator = validator;
            _mailRepository = mailRepository;

        }

        [HttpPost("authenticate")]
        [AllowAnonymous]
        //localhost:5001/api/users/authenticate
        public async Task<IActionResult> Authenticate([FromBody] LoginRequest request)
        {

            var user = await _userService.IsValidUser(request);

            if (user == null)
            {
                return BadRequest("Incorrect username or password!");
            }

            var token = _jWTManagerRepository.GenerateToken(request.UserName);

            if (token == null)
            {
                return Unauthorized("Invalid Attempt!");
            }

            // saving refresh token to the db
            UserRefreshToken obj = new UserRefreshToken
            {
                RefreshToken = token.RefreshToken,
                UserName = request.UserName
            };

            await _userService.AddUserRefreshTokens(obj);

            var response = new LoginRequestResponse()
            {
                Token = token,
                User = new UserViewModel()
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    IsActive = user.IsActive,
                    Role = user.Role,
                    RefID = user.RefID
                }
            };

            return Ok(response);
        }

        [AllowAnonymous]
        [HttpPost("hash")]
        //localhost:5001/api/users/hash
        public IActionResult HashPassword(string rawstring)
        {
            if (rawstring is not null)
            {

                var passwordHash = PasswordHasherExtensions.HashPasword(rawstring, out var salt);

                return Ok(new
                {
                    RawPassword = rawstring,
                    PasswordHash = passwordHash,
                    Salt = Convert.ToHexString(salt)
                });
            }

            return BadRequest("password is invalid.");
        }

        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResult<bool>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(Dictionary<string, string>), StatusCodes.Status400BadRequest)]
        [HttpPost]
        //localhost:5001/api/users
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var validate = await _validator.ValidateAsync(request);

            if (!validate.IsValid)
            {

                return BadRequest(validate.ToDictionary());
            }

            var result = await _userService.Register(request);

            if (!result.IsSuccessed)
                return BadRequest(result.Message);

            return Ok(result);

        }

        [AllowAnonymous]
        [HttpPost("refresh")]
        //localhost:5001/api/users/refreshtoken
        public async Task<IActionResult> RefreshToken([FromBody] Token token)
        {
            var principal = _jWTManagerRepository.GetPrincipalFromExpiredToken(token.AccessToken);
            var username = principal.Identity?.Name;

            //retrieve the saved refresh token from database
            var savedRefreshToken = await _userService.GetSavedRefreshTokens(username, token.RefreshToken);

            if (savedRefreshToken == null || savedRefreshToken.RefreshToken != token.RefreshToken)
            {
                return Unauthorized("Invalid attempt!");
            }

            var newJwtToken = _jWTManagerRepository.GenerateRefreshToken(username);

            if (newJwtToken == null)
            {
                return Unauthorized("Invalid attempt!");
            }

            // saving refresh token to the db
            UserRefreshToken obj = new UserRefreshToken
            {
                RefreshToken = newJwtToken.RefreshToken,
                UserName = username
            };

            await _userService.RevokeToken(username, token.RefreshToken);
            await _userService.AddUserRefreshTokens(obj);

            return Ok(newJwtToken);

        }

        [Authorize]
        [HttpPut("change-password")]
        //localhost:5001/api/users/{id}
        public async Task<IActionResult> ChangePassword([FromBody] UserChangePasswordRequest request)
        {
            string? userName = User.Identity?.Name;
            if (string.IsNullOrEmpty(userName))
            {
                return Unauthorized();
            }

            var user = await _userService.GetUserByName(userName);

            if (user == null)
            {
                return BadRequest("User not found!");
            }

            //check old password
            if (!PasswordHasherExtensions.VerifyPassword(request.Old, user.Password, Convert.FromHexString(user.Salt)))
            {
                return BadRequest("Old password is not correct!");
            }
            //update new password
            var changePasswordModel = new UserSharepointChangePassword()
            {
                Password = PasswordHasherExtensions.HashPasword(request.New, out var newSalt),
                Salt = Convert.ToHexString(newSalt)
            };

            var isSuccess = await _userService.ChangePassword(user.Id, changePasswordModel);
            if (!isSuccess)
            {
                return BadRequest("Change password fail!");
            }
            return NoContent();
        }

        [AllowAnonymous]
        [HttpGet("test-config")]
        //localhost:5001/api/users/test
        public async Task<IActionResult> TestConfig()
        {
            var gateway = _userService.TestConfig();

            return Ok(gateway);

        }

        [AllowAnonymous]
        [HttpPost("reset/request")]
        //localhost:5001/api/users/reset/request
        public async Task<IActionResult> RequestResetPassword([FromBody] ResetPWRequest resetPWRequest)
        {
            User user = await _userService.GetUserByEmail(resetPWRequest.Email);
            ResetPasswordResponse resetPasswordResponse = new ResetPasswordResponse()
            {
                IsSuccess = false,
                IsUserExsist = false,
                Message = ""
            };

            if (user == null)
            {
                resetPasswordResponse.Message = "User not found!";
                return BadRequest(resetPasswordResponse);
            }
            resetPasswordResponse.IsUserExsist = true;
            UserOTPRequest userOTPRequest = new UserOTPRequest { VerifyCode = new Random().Next(100000, 999999).ToString() };

            if (await _userService.UpdateOTP(user.Id, userOTPRequest))
            {
                var receivers = resetPWRequest.Email;
                EmailTemplates emailTemplate = await _mailRepository.GetEmailTemplateByTemplateID("No001");
                var title = emailTemplate.EmailTitle;
                var content = emailTemplate.Template.Replace("{{VerifyCode}}", userOTPRequest.VerifyCode);

                string emailSentLink = await _mailRepository.SendEmailAsync(receivers, title, content);
                if (emailSentLink == null)
                {
                    resetPasswordResponse.Message = "Failed to send password reset email.";
                    return BadRequest(resetPasswordResponse);
                }
                resetPasswordResponse.IsSuccess = true;
                resetPasswordResponse.Message = "Reset password successfully";
                return Ok(resetPasswordResponse);

            }
            resetPasswordResponse.Message = "Update failed";
            return BadRequest(resetPasswordResponse);
        }
        [AllowAnonymous]
        [HttpPost("reset/verify")]
        //localhost:5001/api/users/reset/verify
        public async Task<IActionResult> RequestVerifyReset([FromBody] VerifyPWRequest verifyRequest)
        {
            User user = await _userService.GetUserByEmail(verifyRequest.Email);
            VerifyPasswordResponse verifyPasswordResponse = new VerifyPasswordResponse()
            {
                IsSuccess = false,
                IsOTPValid = false,
                Message = ""
            };

            if (user == null || user.VerifyCode != verifyRequest.VerifyCode)
            {
                verifyPasswordResponse.Message = "User not found or OTP is invalid.";
                return BadRequest(verifyPasswordResponse);
            }
            verifyPasswordResponse.IsOTPValid = true;
            // Generate a random password
            string newPassword = GenerateRandomPassword();

            // Hash the new password
            var changePasswordModel = new UserSharepointChangePassword()
            {
                Password = PasswordHasherExtensions.HashPasword(newPassword, out var newSalt),
                Salt = Convert.ToHexString(newSalt)
            };
            Account account = await _userService.GetAccountByRefID(user.Id.ToString());
            // Update the user's password
            var isSuccess = await _userService.ChangePassword(account.Id, changePasswordModel);
            if (!isSuccess)
            {
                verifyPasswordResponse.Message = "Failed to change password.";
                return BadRequest(verifyPasswordResponse);
            }

            // Optionally, send the new password to the user's email
            EmailTemplates emailTemplate = await _mailRepository.GetEmailTemplateByTemplateID("No002");
            var emailTitle = emailTemplate.EmailTitle;
            var emailContent = emailTemplate.Template.Replace("{{NewPassword}}", newPassword);
            string emailSentLink = await _mailRepository.SendEmailAsync(user.Email, emailTitle, emailContent);
            if (emailSentLink == null)
            {
                verifyPasswordResponse.Message = "Failed to send email.";
                return BadRequest(verifyPasswordResponse);
            }
            verifyPasswordResponse.IsSuccess = true;
            verifyPasswordResponse.Message = "Password has been reset successfully.";
            return Ok(verifyPasswordResponse);
        }
        [AllowAnonymous]
        [HttpPost("authenticate/office365")]
        public async Task<IActionResult> Office365Authenticate(LoginOffice365Request loginOffice365Request)
        {
            if (string.IsNullOrEmpty(loginOffice365Request?.Token))
            {
                return BadRequest("Access token is required.");
            }

            try
            {
                Office365UserInfo user365Info = await GraphApiHelper.GetUserInfoAsync(loginOffice365Request.Token);
                //User user = await _userService.GetUserByEmail(user365Info.UserPrincipalName!);
                if (user365Info == null)
                {
                    return BadRequest("User does not exist");
                }
                //Account account = await _userService.GetAccountByRefID(user.Id.ToString());
                var token = _jWTManagerRepository.GenerateToken(user365Info.UserPrincipalName!);

                if (token == null)
                {
                    return Unauthorized("Invalid Attempt!");
                }

                // saving refresh token to the db
                UserRefreshToken obj = new UserRefreshToken
                {
                    RefreshToken = token.RefreshToken,
                    UserName = user365Info.UserPrincipalName!
                };

                await _userService.AddUserRefreshTokens(obj);

                var response = new LoginRequestResponse()
                {
                    Token = token,
                    User = new UserViewModel()
                    {
                        //Id = user365Info.id,
                        UserName = user365Info.UserPrincipalName!,
                        //IsActive = account.IsActive!,
                        //Role = account.Role!,
                        //RefID = account.RefID!
                    }
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, "An error occurred while processing your request.");
            }
        }

        private string GenerateRandomPassword(int length = 12)
        {
            const string validChars = "ABCDEFGHJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
            Random random = new Random();
            char[] chars = new char[length];
            for (int i = 0; i < length; i++)
            {
                chars[i] = validChars[random.Next(validChars.Length)];
            }
            return new string(chars);
        }

    }*/
}
