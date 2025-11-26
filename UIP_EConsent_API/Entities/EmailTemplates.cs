namespace UIP_EConsent_API.Entities
{
    public class EmailTemplates
    {
        public int Id { get; set; }
        public string TemplateID { get; set; }
        public string Description { get; set; }
        public string Receivers { get; set; }
        public string CCEmails { get; set; }
        public string NotifyTitle { get; set; }
        public string NotifyContent { get; set; }
        public string EmailTitle { get; set; }
        public string Template { get; set; }
        public string Params { get; set; }
        public string Status { get; set; }
    }
}
