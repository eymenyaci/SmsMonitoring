using System.Text.Json.Serialization;

namespace SmsGateway.Providers.Telnyx.Models
{
    public class TelnyxSmsResponse
    {
        [JsonPropertyName("data")]
        public TelnyxMessageData Data { get; set; } = new();
    }

    public class TelnyxMessageData
    {
        [JsonPropertyName("record_type")]
        public string RecordType { get; set; } = string.Empty;
        
        [JsonPropertyName("direction")]
        public string Direction { get; set; } = string.Empty;
        
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
        
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;
        
        [JsonPropertyName("organization_id")]
        public string OrganizationId { get; set; } = string.Empty;
        
        [JsonPropertyName("messaging_profile_id")]
        public string MessagingProfileId { get; set; } = string.Empty;
        
        [JsonPropertyName("from")]
        public TelnyxPhoneInfo From { get; set; } = new();
        
        [JsonPropertyName("to")]
        public List<TelnyxToInfo> To { get; set; } = new();
        
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
        
        [JsonPropertyName("webhook_url")]
        public string WebhookUrl { get; set; } = string.Empty;
        
        [JsonPropertyName("encoding")]
        public string Encoding { get; set; } = string.Empty;
        
        [JsonPropertyName("parts")]
        public int Parts { get; set; }
        
        [JsonPropertyName("cost")]
        public TelnyxCost Cost { get; set; } = new();
        
        [JsonPropertyName("received_at")]
        public DateTime? ReceivedAt { get; set; }
        
        [JsonPropertyName("sent_at")]
        public DateTime? SentAt { get; set; }
        
        [JsonPropertyName("completed_at")]
        public DateTime? CompletedAt { get; set; }
        
        [JsonPropertyName("valid_until")]
        public DateTime? ValidUntil { get; set; }
        
        [JsonPropertyName("errors")]
        public List<object> Errors { get; set; } = new();
    }

    public class TelnyxPhoneInfo
    {
        [JsonPropertyName("phone_number")]
        public string PhoneNumber { get; set; } = string.Empty;
        
        [JsonPropertyName("carrier")]
        public string Carrier { get; set; } = string.Empty;
        
        [JsonPropertyName("line_type")]
        public string LineType { get; set; } = string.Empty;
    }

    public class TelnyxToInfo
    {
        [JsonPropertyName("phone_number")]
        public string PhoneNumber { get; set; } = string.Empty;
        
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;
        
        [JsonPropertyName("carrier")]
        public string Carrier { get; set; } = string.Empty;
        
        [JsonPropertyName("line_type")]
        public string LineType { get; set; } = string.Empty;
    }

    public class TelnyxCost
    {
        [JsonPropertyName("amount")]
        public string Amount { get; set; } = string.Empty;
        
        [JsonPropertyName("currency")]
        public string Currency { get; set; } = string.Empty;
    }
}