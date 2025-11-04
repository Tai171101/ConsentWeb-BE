using System;

namespace UIP_EConsent_API.Models
{
    public class HalitosisResultModel
    {
        public string? Lang { get; set; }
        public int? TotalScore { get; set; }
        public string? RiskLevel { get; set; }
        public DateTime? SubmittedDate { get; set; }
        public string? q1_Answer { get; set; }
        public string? q2_Answer { get; set; }
        public string? q3_Answer { get; set; }
        public string? q4_Answer { get; set; }
        public string? q5_Answer { get; set; }
        public string? q6_Answer { get; set; }
        public string? q7_Answer { get; set; }
        public string? q8_Answer { get; set; }
        public string? q9_Answer { get; set; }
        public string? q10_Answer { get; set; }
        public string? q11_Answer { get; set; }
        public string? q12_Answer { get; set; }
        public string? q13_Answer { get; set; }
        public string? q14_Answer { get; set; }
        public string? q15_Answer { get; set; }
        public string? UserEmail { get; set; }
        public string? EmailBody { get; set; }
        public string? GeneralAdvice { get; set; }
        public string? PersonalizedAdvice { get; set; }
        public string? SendEmail { get; set; }
    }
}