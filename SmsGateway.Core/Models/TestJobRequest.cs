using SmsGateway.Core.Enums;

namespace SmsGateway.Core.Models
{
    public class TestJobRequest
    {
        public string JobId { get; set; } = Guid.NewGuid().ToString();
        public DateTime StartedAt { get; set; } = DateTime.UtcNow;
        public List<ProviderType> Providers { get; set; } = new();
        public List<TestTarget> Targets { get; set; } = new();
        public string TestMessage { get; set; } = string.Empty;
    }
}