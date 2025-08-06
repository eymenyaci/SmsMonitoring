using SmsGateway.Core.Models;

namespace SmsGateway.Core.Interfaces
{
    public interface ISmsProvider
    {
        Task<SmsResponse> SendSmsAsync(SmsRequest request);
        Task<bool> ProcessWebhookAsync(WebhookRequest webhook);
        string ProviderName { get; }
    }
}