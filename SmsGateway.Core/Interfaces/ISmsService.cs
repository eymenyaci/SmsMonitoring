using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;

namespace SmsGateway.Core.Interfaces
{
    public interface ISmsService
    {
        Task<SmsResponse> SendSmsAsync(SmsRequest request);
        Task<bool> ProcessWebhookAsync(ProviderType provider, WebhookRequest webhook);
        Task<List<SmsResponse>> GetSmsHistoryAsync(string? phoneNumber = null, int skip = 0, int take = 50);
    }
}