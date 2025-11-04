namespace UIP_EConsent_API.Models
{
    public class Attendance
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public int ID { get; set; }
        public string Room_ID { get; set; }
        public string? Full_Name { get; set; }
        public string? Code_OTP { get; set; }
        public string? Email { get; set; }
        public string? Phone_Number { get; set; }
        public string? JobTitle { get; set; }
        public string? Department { get; set; }
        public string? Company { get; set; }
        public string? Type_Attendance { get; set; }
        public bool Required { get; set; }
        public bool Attended { get; set; }
        public bool Manual { get; set; }
        public string? Attendance_Time_Manual { get; set; }
        public string? Attendance_Time { get; set; }
        public bool IsSendMail { get; set; }
        public string Unique_ID { get; set; }
        public string Change_Key { get; set; }
    }
}