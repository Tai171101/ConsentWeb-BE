namespace UIP_EConsent_API.Models
{
    public class SubmissionCacheEntry
    {
        public int FormSubmissionId { get; set; }
        public int? OtpLogId { get; set; }
        public string Email { get; set; }
        public string FullName { get; set; }
        public string Language { get; set; }
        public string Status { get; set; } = "Pending";
        public string GUID_Submission { get; set; }
        public string GUID_Form { get; set; }
        public string DepartmentName { get; set; }
        public int OtpRequestCount { get; set; } = 0;
        public DateTime LastOtpSentTime { get; set; } = DateTime.MinValue;
        public DateTime ExpireAt { get; set; }
    }


}