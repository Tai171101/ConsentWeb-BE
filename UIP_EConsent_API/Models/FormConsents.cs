using System.Text.Json.Serialization;
using UIP_EConsent_API.Utilities;

namespace UIP_EConsent_API.Models
{
    public class FormConsents
    {
        public int ID { get; set; }
        public int? Form_IdId { get; set; }
        public int? Consent_IdId { get; set; }
        [JsonConverter(typeof(NumberToStringConverter))]
        public string? Consent_No { get; set; }
        [JsonConverter(typeof(YesNoStringToBoolConverter))]
        public bool Is_Required { get; set; }
        [JsonConverter(typeof(YesNoStringToBoolConverter))]
        public bool Is_Default_Checked { get; set; }
    }
}