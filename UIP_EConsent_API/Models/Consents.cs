namespace UIP_EConsent_API.Models
{
    public class Consents
    {
        public int ID { get; set; }
        public string? Consent_Code { get; set; }
        public string? Consent_Name_VI { get; set; }
        public string? Consent_Desc_VI { get; set; }
        public string? Consent_Name_EN { get; set; }
        public string? Consent_Desc_EN { get; set; }
        public string? ViewDetails_Vi { get; set; }
        public string? ViewDetails_En { get; set; }
        public string? DefaultSelected { get; set; }
    }
}