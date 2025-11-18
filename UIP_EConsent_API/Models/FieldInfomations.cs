using System.Text.Json.Serialization;
using UIP_EConsent_API.Utilities;

namespace UIP_EConsent_API.Models
{
    public class FieldInfomations
    {
        public int ID { get; set; }
        public string? Field_Code { get; set; }
        public string? Field_Key { get; set; }
        public string? Question_Name_VI { get; set; }
        public string? Question_Name_EN { get; set; }
        public string? Field_Type { get; set; }
        public string? Field_Choice_Value_VI { get; set; }
        public string? Field_Choice_Value_EN { get; set; }
        public string? Default_Value { get; set; }
        public string? Field_Desc { get; set; }
        public string? Field_Valid_Input { get; set; }
        public string? DefaultSelected { get; set; }

        [JsonConverter(typeof(YesNoStringToBoolConverter))]
        public bool IsInputCheckEmail { get; set; }
        [JsonConverter(typeof(YesNoStringToBoolConverter))]
        public bool Is_Required { get; set; }
    }
}