using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json;
using UIP_EConsent_API.Entities;
using UIP_EConsent_API.Extensions;
using UIP_EConsent_API.Repositories.Sharepoints;
using UIP_EConsent_API.ViewModels.Common;
using UIP_EConsent_API.ViewModels.System.Login;
using UIP_EConsent_API.ViewModels.System.User;
using System.Text.Json.Nodes;
using UIP_EConsent_API.Entities;
using System.Net.Http.Headers;

namespace UIP_EConsent_API.Repositories.Users
{
    public class UserRepository : IUserRepository
    {
        private readonly ISharepointRepository _sharepointHelper;
        private readonly IMemoryCache _cache;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;

        public UserRepository(
         ISharepointRepository sharepointHelper, IConfiguration configuration, IMemoryCache cache, HttpClient httpClient)
        {
            _sharepointHelper = sharepointHelper;
            _configuration = configuration;
            _cache = cache;
        }

        public async Task<int> AddUserRefreshTokens(UserRefreshToken user)
        {
            if (user == null) throw new ArgumentNullException("");

            _cache.Set(user.UserName, user);

            return 1;
        }

        public async Task<Account> IsValidUser(LoginRequest request)
        {
            var user = await _sharepointHelper.GetItem<Account>("Accounts", $"filter= UserName eq '{request.UserName}'");

            if (user != null || user != default)
            {
                if (PasswordHasherExtensions.VerifyPassword(request.Password, user.Password, Convert.FromHexString(user.Salt)))
                {
                    return user;
                }
            }

            return null;
        }

        public async Task<UserRefreshToken> GetSavedRefreshTokens(string username, string refreshtoken)
        {
            var token = _cache.Get<UserRefreshToken>(username);

            return token;
        }

        public async Task<ApiResult<Account>> GetUserById(int id)
        {
            try
            {
                var user = await _sharepointHelper.GetItem<Account>("Accounts", id);

                if (user == null)
                    return new ApiErrorResult<Account>($"user {id} is not found");

                return new ApiSuccessResult<Account>(user);
            }
            catch (Exception)
            {
                return new ApiErrorResult<Account>($"user {id} is not found");
            }

        }

        public async Task RevokeToken(string username, string refreshtoken)
        {
            _cache.Remove(username);
        }

        public async Task<bool> ChangePassword(int id, UserSharepointChangePassword request)
        {
            var response = await _sharepointHelper.UpdateItem("Accounts", id, request);

            return response.IsSuccessed;
        }

        public async Task<Account> GetUserByName(string userName)
        {
            var user = await _sharepointHelper.GetItem<Account>("Accounts", $"filter= UserName eq '{userName}'");

            return user;
        }

        public async Task<ApiResult<bool>> Register(RegisterRequest request)
        {
            if (await GetUserByName(request.UserName) != null)
            {
                return new ApiErrorResult<bool>("Tài khoản đã tồn tại");
            }

            var passwordHash = PasswordHasherExtensions.HashPasword(request.Password, out var salt);

            var account = new Account()
            {
                UserName = request.UserName,
                Password = passwordHash,
                RefID = request.RefID,
                IsActive = request.IsActive,
                Role = request.Role,
                Salt = Convert.ToHexString(salt)
            };

            var result = await _sharepointHelper
                .PostItemAsync<Account>($"{_configuration["ApiSettings:GatewayAddress"]}_api/web/lists/getbytitle('Accounts')/items",
                (JsonObject)JsonNode.Parse(JsonConvert.SerializeObject(account)));

            if (result.IsSuccessed)
            {
                return new ApiSuccessResult<bool>();
            }

            return new ApiErrorResult<bool>("Đăng ký không thành công");
        }

        public string TestConfig()
        {
            return _configuration["ApiSettings:GatewayAddress"];
        }

        public async Task<User> GetUserByEmail(string email)
        {
            var user = await _sharepointHelper.GetItem<User>("Users", $"filter= Email eq '{email}'");

            return user;
        }
        public async Task<Account> GetAccountByRefID(string refID)
        {
            var user = await _sharepointHelper.GetItem<Account>("Accounts", $"filter= RefID eq '{refID}'");

            return user;
        }

        public async Task<UserInfo?> Office365GetUserDetails(string email)
        {
            try
            {
                // Lấy Access Token bằng tài khoản cung cấp
                string token = await Office365GetAccessToken();

                // Cấu hình yêu cầu đến Microsoft Graph API
                var requestUrl = $"https://graph.microsoft.com/v1.0/users/{email}";
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

                // Gửi yêu cầu đến Microsoft Graph API
                var response = await _httpClient.GetAsync(requestUrl);

                if (!response.IsSuccessStatusCode)
                {
                    Console.WriteLine($"Failed to fetch user details: {response.StatusCode}");
                    return null;
                }

                var json = await response.Content.ReadAsStringAsync();
                var user = JsonConvert.DeserializeObject<UserInfo>(json);

                return user;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching user details: {ex.Message}");
                return null;
            }
        }

        private async Task<string> Office365GetAccessToken()
        {
            try
            {
                // Cấu hình thông tin ứng dụng từ appsettings.json
                string tenantId = _configuration["AzureAd:TenantId"];
                string clientId = _configuration["AzureAd:ClientId"];
                string clientSecret = _configuration["AzureAd:ClientSecret"];
                string authority = $"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token";

                // Chuẩn bị nội dung yêu cầu
                var formContent = new FormUrlEncodedContent(new[]
                {
                new KeyValuePair<string, string>("client_id", clientId),
                new KeyValuePair<string, string>("scope", "https://graph.microsoft.com/.default"),
                new KeyValuePair<string, string>("client_secret", clientSecret),
                new KeyValuePair<string, string>("grant_type", "client_credentials")
            });

                // Gửi yêu cầu nhận token
                var response = await _httpClient.PostAsync(authority, formContent);

                if (!response.IsSuccessStatusCode)
                {
                    throw new Exception($"Failed to get access token: {response.ReasonPhrase}");
                }

                var json = await response.Content.ReadAsStringAsync();
                var tokenResponse = JsonConvert.DeserializeObject<TokenResponse>(json);

                return tokenResponse?.AccessToken ?? throw new Exception("Access token not found.");
            }
            catch (Exception ex)
            {
                throw new Exception($"Error retrieving access token: {ex.Message}");
            }
        }
        public async Task<bool> UpdateOTP(int id, UserOTPRequest request)
        {
            var response = await _sharepointHelper.UpdateItem("Users", id, request);
            return response.IsSuccessed;
        }
    }
}
