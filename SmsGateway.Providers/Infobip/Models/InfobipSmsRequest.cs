using System.Text.Json.Serialization;

namespace SmsGateway.Providers.Infobip.Models
{
    public class InfobipSmsRequest
    {
        [JsonPropertyName("messages")]
        public List<InfobipMessage> Messages { get; set; } = new();
    }

    public class InfobipMessage
    {
        [JsonPropertyName("from")]
        public string From { get; set; } = string.Empty;
        
        [JsonPropertyName("destinations")]
        public List<InfobipDestination> Destinations { get; set; } = new();
        
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;
        
        [JsonPropertyName("notifyUrl")]
        public string NotifyUrl { get; set; } = string.Empty;
        
        [JsonPropertyName("notifyContentType")]
        public string NotifyContentType { get; set; } = "application/json";
        
        [JsonPropertyName("callbackData")]
        public string? CallbackData { get; set; }
    }

    public class InfobipDestination
    {
        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;
    }
}