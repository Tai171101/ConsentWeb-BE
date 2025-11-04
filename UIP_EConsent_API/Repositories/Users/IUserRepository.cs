using UIP_EConsent_API.Entities;
using UIP_EConsent_API.ViewModels.Common;
using UIP_EConsent_API.ViewModels.System.Login;
using UIP_EConsent_API.ViewModels.System.User;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UIP_EConsent_API.Repositories.Users
{
    public interface IUserRepository
    {
        Task<Account> IsValidUser(LoginRequest request);
        Task<ApiResult<Account>> GetUserById(int id);

        Task<int> AddUserRefreshTokens(UserRefreshToken user);

        Task<UserRefreshToken> GetSavedRefreshTokens(string username, string refreshtoken);

        Task RevokeToken(string username, string refreshtoken);

        Task<bool> ChangePassword(int id, UserSharepointChangePassword request);

        Task<Account> GetUserByName(string userName);
        Task<ApiResult<bool>> Register(RegisterRequest request);
        string TestConfig();
        Task<User> GetUserByEmail(string email);
        Task<Account> GetAccountByRefID(string refID);
        Task<bool> UpdateOTP(int id, UserOTPRequest request);
        Task<UserInfo?> Office365GetUserDetails(string email);
    }
}
