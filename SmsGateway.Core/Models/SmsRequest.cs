using SmsGateway.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace SmsGateway.Core.Models
{
    public class SmsRequest
    {
        [Required]
        [Phone]
        public string To { get; set; } = string.Empty;
        
        [Required]
        [StringLength(160, MinimumLength = 1)]
        public string Message { get; set; } = string.Empty;
        
        public ProviderType Provider { get; set; }
        
        public OperatorType TargetOperator { get; set; }
        
        public string? From { get; set; }
        
        public string? JobId { get; set; }
        
        public Dictionary<string, object>? Metadata { get; set; }
    }
}