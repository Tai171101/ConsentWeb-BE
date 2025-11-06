namespace UIP_EConsent_API.Models
{
    public class FormConsentsSubmission
    {
        public int ID { get; set; }
        public int Form_IdId { get; set; }
        public int Consent_IdId { get; set; }
        public string? Consent_No { get; set; }
        public bool? Is_Required { get; set; }
        public bool? Is_Default_Checked { get; set; }
        public bool? value { get; set; }
        public string? Consent_Code { get; set; }
        public string? Consent_Name_VI { get; set; }
        public string? Consent_Desc_VI { get; set; }
        public string? Consent_Name_EN { get; set; }
        public string? Consent_Desc_EN { get; set; }
    }
}