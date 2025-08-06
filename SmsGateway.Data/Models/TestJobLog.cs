using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using SmsGateway.Core.Enums;

namespace SmsGateway.Data.Models
{
    public class TestJobLog
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;
        
        [BsonElement("jobId")]
        public string JobId { get; set; } = string.Empty;
        
        [BsonElement("startedAt")]
        public DateTime StartedAt { get; set; }
        
        [BsonElement("completedAt")]
        public DateTime? CompletedAt { get; set; }
        
        [BsonElement("totalSent")]
        public int TotalSent { get; set; }
        
        [BsonElement("totalDelivered")]
        public int TotalDelivered { get; set; }
        
        [BsonElement("totalFailed")]
        public int TotalFailed { get; set; }
        
        [BsonElement("providerResults")]
        public List<ProviderTestResult> ProviderResults { get; set; } = new();
        
        [BsonElement("isCompleted")]
        public bool IsCompleted { get; set; }
    }
    
    public class ProviderTestResult
    {
        [BsonElement("provider")]
        [BsonRepresentation(BsonType.String)]
        public ProviderType Provider { get; set; }
        
        [BsonElement("sent")]
        public int Sent { get; set; }
        
        [BsonElement("delivered")]
        public int Delivered { get; set; }
        
        [BsonElement("failed")]
        public int Failed { get; set; }
        
        [BsonElement("averageResponseTime")]
        public TimeSpan? AverageResponseTime { get; set; }
        
        [BsonElement("operatorResults")]
        public List<OperatorTestResult> OperatorResults { get; set; } = new();
    }
    
    public class OperatorTestResult
    {
        [BsonElement("operator")]
        [BsonRepresentation(BsonType.String)]
        public OperatorType Operator { get; set; }
        
        [BsonElement("phoneNumber")]
        public string PhoneNumber { get; set; } = string.Empty;
        
        [BsonElement("messageId")]
        public string? MessageId { get; set; }
        
        [BsonElement("status")]
        [BsonRepresentation(BsonType.String)]
        public SmsStatus Status { get; set; }
        
        [BsonElement("responseTime")]
        public TimeSpan? ResponseTime { get; set; }
        
        [BsonElement("errorMessage")]
        public string? ErrorMessage { get; set; }
    }
}