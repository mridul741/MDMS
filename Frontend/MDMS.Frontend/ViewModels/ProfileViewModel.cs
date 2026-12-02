using System.Text.Json.Serialization;

namespace MDMS.Frontend.ViewModels
{
    public class ProfileViewModel
    {
        [JsonPropertyName("userId")]
        public int UserId { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = "";

        [JsonPropertyName("email")]
        public string Email { get; set; } = "";

        [JsonPropertyName("phone")]
        public string Phone { get; set; } = "";

        [JsonPropertyName("role")]
        public string Role { get; set; } = "";

        [JsonPropertyName("zoneName")]
        public string? ZoneName { get; set; }

        [JsonPropertyName("emailNotificationsEnabled")]
        public bool EmailNotificationsEnabled { get; set; }

        [JsonPropertyName("smsNotificationsEnabled")]
        public bool SmsNotificationsEnabled { get; set; }
    }
}