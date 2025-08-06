using Microsoft.Extensions.Logging;
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;

namespace SmsGateway.Core.Services
{
    public class SmsService : ISmsService
    {
        private readonly ILogger<SmsService> _logger;
        private readonly Dictionary<ProviderType, ISmsProvider> _providers;

        public SmsService(
            ILogger<SmsService> logger,
            IEnumerable<ISmsProvider> providers)
        {
            _logger = logger;
            _providers = providers.ToDictionary(p =>
                Enum.Parse<ProviderType>(p.ProviderName), p => p);
        }

        public async Task<SmsResponse> SendSmsAsync(SmsRequest request)
        {
            try
            {
                _logger.LogInformation("Starting SMS send process for {Provider} to {PhoneNumber}",
                    request.Provider, request.To);

                if (!_providers.TryGetValue(request.Provider, out var provider))
                {
                    _logger.LogError("Provider {Provider} not found", request.Provider);
                    return new SmsResponse
                    {
                        IsSuccess = false,
                        Status = SmsStatus.Failed,
                        Provider = request.Provider,
                        TargetOperator = request.TargetOperator,
                        JobId = request.JobId,
                        ErrorMessage = $"Provider {request.Provider} not configured"
                    };
                }

                // Send SMS via provider
                var response = await provider.SendSmsAsync(request);

                _logger.LogInformation("SMS process completed for MessageId: {MessageId}, Status: {Status}",
                    response.MessageId, response.Status);

                return response;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send SMS via {Provider} to {PhoneNumber}",
                    request.Provider, request.To);

                return new SmsResponse
                {
                    IsSuccess = false,
                    Status = SmsStatus.Failed,
                    Provider = request.Provider,
                    TargetOperator = request.TargetOperator,
                    JobId = request.JobId,
                    ErrorMessage = ex.Message
                };
            }
        }

        public async Task<bool> ProcessWebhookAsync(ProviderType provider, WebhookRequest webhook)
        {
            try
            {
                _logger.LogInformation("Processing webhook for {Provider}, MessageId: {MessageId}",
                    provider, webhook.MessageId);

                // Process via provider for additional logic
                if (_providers.TryGetValue(provider, out var providerService))
                {
                    await providerService.ProcessWebhookAsync(webhook);
                }

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process webhook for MessageId: {MessageId}",
                    webhook.MessageId);
                return false;
            }
        }

        public async Task<List<SmsResponse>> GetSmsHistoryAsync(string? phoneNumber = null, int skip = 0, int take = 50)
        {
            // Bu method şimdilik boş implementation
            await Task.CompletedTask;
            return new List<SmsResponse>();
        }
    }
}