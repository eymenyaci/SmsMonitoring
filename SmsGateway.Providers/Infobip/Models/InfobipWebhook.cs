using System.Text.Json.Serialization;

namespace SmsGateway.Providers.Infobip.Models
{
    public class InfobipWebhook
    {
        [JsonPropertyName("results")]
        public List<InfobipDeliveryResult> Results { get; set; } = new();
    }

    public class InfobipDeliveryResult
    {
        [JsonPropertyName("price")]
        public InfobipPrice Price { get; set; } = new();
        
        [JsonPropertyName("status")]
        public InfobipStatus Status { get; set; } = new();
        
        [JsonPropertyName("error")]
        public InfobipError Error { get; set; } = new();
        
        [JsonPropertyName("messageId")]
        public string MessageId { get; set; } = string.Empty;
        
        [JsonPropertyName("doneAt")]
        public DateTime DoneAt { get; set; }
        
        [JsonPropertyName("smsCount")]
        public int SmsCount { get; set; }
        
        [JsonPropertyName("sentAt")]
        public DateTime SentAt { get; set; }
        
        [JsonPropertyName("callbackData")]
        public string? CallbackData { get; set; }
        
        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;
    }

    public class InfobipPrice
    {
        [JsonPropertyName("pricePerMessage")]
        public decimal PricePerMessage { get; set; }
        
        [JsonPropertyName("currency")]
        public string Currency { get; set; } = string.Empty;
    }

    public class InfobipError
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
        
        [JsonPropertyName("groupId")]
        public int GroupId { get; set; }
        
        [JsonPropertyName("groupName")]
        public string GroupName { get; set; } = string.Empty;
        
        [JsonPropertyName("permanent")]
        public bool Permanent { get; set; }
    }
}