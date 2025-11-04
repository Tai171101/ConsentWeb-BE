using Newtonsoft.Json;
using System.ComponentModel.DataAnnotations;

namespace UIP_EConsent_API.ViewModels.System.User
{
    public class Office365UserInfo
    {
        public string? ODataContext { get; set; }

        public List<string>? BusinessPhones { get; set; }

        public string? DisplayName { get; set; }

        public string? GivenName { get; set; }

        public string? JobTitle { get; set; }

        public string? Mail { get; set; }

        public string? MobilePhone { get; set; }

        public string? OfficeLocation { get; set; }

        public string? PreferredLanguage { get; set; }

        public string? Surname { get; set; }

        public string? UserPrincipalName { get; set; }

        public string? Id { get; set; }
    }
}
