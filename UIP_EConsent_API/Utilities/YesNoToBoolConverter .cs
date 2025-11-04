using System.Text.Json;
using System.Text.Json.Serialization;

namespace UIP_EConsent_API.Utilities
{
    public class YesNoStringToBoolConverter : JsonConverter<bool>
    {
        public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.String)
            {
                var strValue = reader.GetString()?.Trim().ToLower();
                return strValue == "yes";
            }

            // fallback nếu dữ liệu không phải string
            if (reader.TokenType == JsonTokenType.True)
                return true;
            if (reader.TokenType == JsonTokenType.False)
                return false;

            return false;
        }

        // Serialize ra dạng bool true/false bình thường
        public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options)
        {
            writer.WriteBooleanValue(value);
        }
    }
}