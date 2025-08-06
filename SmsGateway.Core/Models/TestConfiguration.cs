using SmsGateway.Core.Enums;

namespace SmsGateway.Core.Models
{
    public class TestConfiguration
    {
        public int IntervalMinutes { get; set; } = 15;
        public List<TestTarget> TestTargets { get; set; } = new();
        public string TestMessage { get; set; } = "SMS delivery test from {provider} at {timestamp}";
        public bool IsActive { get; set; } = true;
    }

    public class TestTarget
    {
        public string PhoneNumber { get; set; } = string.Empty;
        public OperatorType Operator { get; set; }
        public string OperatorName { get; set; } = string.Empty;
    }
}