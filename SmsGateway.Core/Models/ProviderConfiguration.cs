using SmsGateway.Core.Enums;

namespace SmsGateway.Core.Models
{
    public class ProviderConfiguration
    {
        public ProviderType Provider { get; set; }
        public string ApiKey { get; set; } = string.Empty;
        public string ApiUrl { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty;
        public string WebhookUrl { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public Dictionary<string, string>? AdditionalSettings { get; set; }
    }
    
    public class TelnyxConfiguration : ProviderConfiguration
    {
        public string MessagingProfileId { get; set; } = string.Empty;
    }
    
    public class InfobipConfiguration : ProviderConfiguration
    {
        public string NotifyContentType { get; set; } = "application/json";
    }
}