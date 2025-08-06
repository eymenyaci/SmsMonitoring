using SmsGateway.Core.Enums;

namespace SmsGateway.Core.Models
{
    public class WebhookRequest
    {
        public string MessageId { get; set; } = string.Empty;
        public ProviderType Provider { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime? DeliveredAt { get; set; }
        public DateTime? SentAt { get; set; }
        public string? ErrorCode { get; set; }
        public string? ErrorMessage { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Carrier { get; set; }
        public decimal? Cost { get; set; }
        public string? Currency { get; set; }
        public string? CallbackData { get; set; }
        public Dictionary<string, object>? RawData { get; set; }
    }
}