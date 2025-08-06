using System.Text.Json.Serialization;

namespace SmsGateway.Providers.Infobip.Models
{
    public class InfobipSmsResponse
    {
        [JsonPropertyName("messages")]
        public List<InfobipResponseMessage> Messages { get; set; } = new();
    }

    public class InfobipResponseMessage
    {
        [JsonPropertyName("messageId")]
        public string MessageId { get; set; } = string.Empty;
        
        [JsonPropertyName("status")]
        public InfobipStatus Status { get; set; } = new();
        
        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;
    }

    public class InfobipStatus
    {
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;
        
        [JsonPropertyName("groupId")]
        public int GroupId { get; set; }
        
        [JsonPropertyName("groupName")]
        public string GroupName { get; set; } = string.Empty;
        
        [JsonPropertyName("id")]
        public int Id { get; set; }
        
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }
}