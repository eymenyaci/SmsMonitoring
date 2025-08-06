using System.Text.Json.Serialization;

namespace SmsGateway.Providers.Telnyx.Models
{
    public class TelnyxWebhook
    {
        [JsonPropertyName("data")]
        public TelnyxWebhookData Data { get; set; } = new();
        
        [JsonPropertyName("meta")]
        public TelnyxWebhookMeta Meta { get; set; } = new();
    }

    public class TelnyxWebhookData
    {
        [JsonPropertyName("event_type")]
        public string EventType { get; set; } = string.Empty;
        
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
        
        [JsonPropertyName("occurred_at")]
        public DateTime OccurredAt { get; set; }
        
        [JsonPropertyName("payload")]
        public TelnyxMessageData Payload { get; set; } = new();
        
        [JsonPropertyName("record_type")]
        public string RecordType { get; set; } = string.Empty;
    }

    public class TelnyxWebhookMeta
    {
        [JsonPropertyName("attempt")]
        public int Attempt { get; set; }
        
        [JsonPropertyName("delivered_to")]
        public string DeliveredTo { get; set; } = string.Empty;
    }
}