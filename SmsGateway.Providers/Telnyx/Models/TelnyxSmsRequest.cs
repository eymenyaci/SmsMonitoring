using System.Text.Json.Serialization;

namespace SmsGateway.Providers.Telnyx.Models
{
    public class TelnyxSmsRequest
    {
        [JsonPropertyName("from")]
        public string From { get; set; } = string.Empty;
        
        [JsonPropertyName("messaging_profile_id")]
        public string MessagingProfileId { get; set; } = string.Empty;
        
        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;
        
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
        
        [JsonPropertyName("webhook_url")]
        public string WebhookUrl { get; set; } = string.Empty;
        
        [JsonPropertyName("use_profile_webhooks")]
        public bool UseProfileWebhooks { get; set; } = false;
    }
}