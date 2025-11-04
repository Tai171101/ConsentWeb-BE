using Newtonsoft.Json;
using System.Text.Json.Serialization;
using UIP_EConsent_API.Models.SharepointColumns;

namespace UIP_EConsent_API.Models
{
    public class RollCall
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public int ID { get; set; }
        public string Room_ID { get; set; }
        public string Subject { get; set; }
        public string? Start_Time { get; set; }
        public string? End_Time { get; set; }
        public string? Open_At { get; set; }
        public string? Close_At { get; set; }
        public string Duration { get; set; }
        public string Organizer { get; set; }
        public Hyperlink Link { get; set; }
        public bool Allow_External { get; set; }
        public string Unique_ID { get; set; }
        public string Change_Key { get; set; }

    }
}
