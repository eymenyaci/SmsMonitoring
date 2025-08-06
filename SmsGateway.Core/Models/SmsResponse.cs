using SmsGateway.Core.Enums;

namespace SmsGateway.Core.Models
{
    public class SmsResponse
    {
        public string MessageId { get; set; } = string.Empty;
        public bool IsSuccess { get; set; }
        public string? ErrorMessage { get; set; }
        public SmsStatus Status { get; set; }
        public ProviderType Provider { get; set; }
        public OperatorType TargetOperator { get; set; }
        public string? JobId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public TimeSpan? ResponseTime { get; set; }
        public decimal? Cost { get; set; }
        public string? Currency { get; set; }
    }
}