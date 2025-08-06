using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SmsGateway.Core.Enums;

namespace SmsGateway.Data.Models
{
    public class SmsLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;
        
        [BsonElement("messageId")]
        public string MessageId { get; set; } = string.Empty;
        
        [BsonElement("jobId")]
        public string? JobId { get; set; }
        
        [BsonElement("to")]
        public string To { get; set; } = string.Empty;
        
        [BsonElement("from")]
        public string? From { get; set; }
        
        [BsonElement("message")]
        public string Message { get; set; } = string.Empty;
        
        [BsonElement("provider")]
        [BsonRepresentation(BsonType.String)]
        public ProviderType Provider { get; set; }
        
        [BsonElement("targetOperator")]
        [BsonRepresentation(BsonType.String)]
        public OperatorType TargetOperator { get; set; }
        
        [BsonElement("status")]
        [BsonRepresentation(BsonType.String)]
        public SmsStatus Status { get; set; }
        
        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        [BsonElement("sentAt")]
        public DateTime? SentAt { get; set; }
        
        [BsonElement("deliveredAt")]
        public DateTime? DeliveredAt { get; set; }
        
        [BsonElement("responseTime")]
        public TimeSpan? ResponseTime { get; set; }
        
        [BsonElement("errorMessage")]
        public string? ErrorMessage { get; set; }
        
        [BsonElement("errorCode")]
        public string? ErrorCode { get; set; }
        
        [BsonElement("carrier")]
        public string? Carrier { get; set; }
        
        [BsonElement("cost")]
        public decimal? Cost { get; set; }
        
        [BsonElement("currency")]
        public string? Currency { get; set; }
        
        [BsonElement("parts")]
        public int? Parts { get; set; }
        
        [BsonElement("encoding")]
        public string? Encoding { get; set; }
        
        [BsonElement("callbackData")]
        public string? CallbackData { get; set; }
        
        [BsonElement("metadata")]
        public Dictionary<string, object>? Metadata { get; set; }
        
        [BsonElement("providerRequest")]
        public Dictionary<string, object>? ProviderRequest { get; set; }
        
        [BsonElement("providerResponse")]
        public Dictionary<string, object>? ProviderResponse { get; set; }
        
        [BsonElement("webhookData")]
        public Dictionary<string, object>? WebhookData { get; set; }
    }
}