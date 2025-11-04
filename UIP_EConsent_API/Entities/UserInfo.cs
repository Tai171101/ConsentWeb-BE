using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Text.Json.Serialization;

namespace UIP_EConsent_API.Entities
{
    public class UserInfo
    {
        [JsonProperty("displayName")]
        public string? DisplayName { get; set; }

        [JsonProperty("mail")]
        public string? Email { get; set; }

        [JsonProperty("userPrincipalName")]
        public string? UserPrincipalName { get; set; }

        [JsonProperty("jobTitle")]
        public string? JobTitle { get; set; }

        [JsonProperty("department")]
        public string? Department { get; set; }

        [JsonProperty("mobilePhone")]
        public string? PhoneNumber { get; set; }

        [JsonProperty("companyName")]
        public string? Company { get; set; }
    }
}