namespace UIP_EConsent_API.Models
{
    public class FormsSubmission
    {
        public int? ID { get; set; }
        public int? Department_IdId { get; set; }
        public string? Department_Name { get; set; }
        public string? Form_Title_VI { get; set; }
        public string? Form_Code_VI { get; set; }
        public string? Form_Title_EN { get; set; }
        public string? Form_Code_EN { get; set; }
        public string? QRCode { get; set; }
        public string? GUID_Form { get; set; }
        public string? Client_GUID { get; set; }
        public string? Language { get; set; }
    }
}