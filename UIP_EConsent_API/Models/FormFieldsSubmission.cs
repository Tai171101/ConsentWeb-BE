namespace UIP_EConsent_API.Models
{
    public class FormFieldsSubmission
    {
        public int ID { get; set; }
        public int Form_IdId { get; set; }
        public int Field_IdId { get; set; }
        public string? Field_No { get; set; }
        public bool? Is_Required { get; set; }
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
        public string? ValueInput { get; set; }
        public bool? IsInputCheckEmail { get; set; }
        public bool? FieldIs_Required { get; set; }
    }
}