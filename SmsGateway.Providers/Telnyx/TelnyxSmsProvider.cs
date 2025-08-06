// SmsGateway.Providers/Telnyx/TelnyxSmsProvider.cs
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;
using SmsGateway.Providers.Telnyx.Models;

namespace SmsGateway.Providers.Telnyx
{
    public class TelnyxSmsProvider : ISmsProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TelnyxSmsProvider> _logger;
        private readonly TelnyxConfiguration _configuration;

        public string ProviderName => "Telnyx";

        public TelnyxSmsProvider(
            HttpClient httpClient, 
            ILogger<TelnyxSmsProvider> logger,
            TelnyxConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _configuration = configuration;
            
            // Set authorization header
            _httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _configuration.ApiKey);
        }

        public async Task<SmsResponse> SendSmsAsync(SmsRequest request)
        {
            var startTime = DateTime.UtcNow;
            
            try
            {
                var telnyxRequest = new TelnyxSmsRequest
                {
                    From = _configuration.From,
                    MessagingProfileId = _configuration.MessagingProfileId,
                    To = request.To,
                    Text = request.Message,
                    WebhookUrl = _configuration.WebhookUrl,
                    UseProfileWebhooks = false
                };

                var json = JsonSerializer.Serialize(telnyxRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                _logger.LogInformation("Sending SMS via Telnyx to {PhoneNumber}", request.To);

                var response = await _httpClient.PostAsync(_configuration.ApiUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();
                var responseTime = DateTime.UtcNow - startTime;

                if (response.IsSuccessStatusCode)
                {
                    var telnyxResponse = JsonSerializer.Deserialize<TelnyxSmsResponse>(responseContent);

                    if (telnyxResponse?.Data != null)
                    {
                        _logger.LogInformation("SMS sent successfully via Telnyx. MessageId: {MessageId}", telnyxResponse.Data.Id);

                        var cost = decimal.TryParse(telnyxResponse.Data.Cost.Amount, out var costValue) ? costValue : (decimal?)null;

                        return new SmsResponse
                        {
                            MessageId = telnyxResponse.Data.Id,
                            IsSuccess = true,
                            Status = MapTelnyxStatusToSmsStatus(telnyxResponse.Data.To.FirstOrDefault()?.Status),
                            Provider = ProviderType.Telnyx,
                            TargetOperator = request.TargetOperator,
                            JobId = request.JobId,
                            ResponseTime = responseTime,
                            Cost = cost,
                            Currency = telnyxResponse.Data.Cost.Currency
                        };
                    }
                }

                _logger.LogError("Failed to send SMS via Telnyx. Status: {StatusCode}, Response: {Response}", 
                    response.StatusCode, responseContent);

                return new SmsResponse
                {
                    MessageId = string.Empty,
                    IsSuccess = false,
                    Status = SmsStatus.Failed,
                    Provider = ProviderType.Telnyx,
                    TargetOperator = request.TargetOperator,
                    JobId = request.JobId,
                    ErrorMessage = $"HTTP {response.StatusCode}: {responseContent}",
                    ResponseTime = responseTime
                };
            }
            catch (Exception ex)
            {
                var responseTime = DateTime.UtcNow - startTime;
                _logger.LogError(ex, "Exception occurred while sending SMS via Telnyx to {PhoneNumber}", request.To);

                return new SmsResponse
                {
                    MessageId = string.Empty,
                    IsSuccess = false,
                    Status = SmsStatus.Failed,
                    Provider = ProviderType.Telnyx,
                    TargetOperator = request.TargetOperator,
                    JobId = request.JobId,
                    ErrorMessage = ex.Message,
                    ResponseTime = responseTime
                };
            }
        }

        public async Task<bool> ProcessWebhookAsync(WebhookRequest webhook)
        {
            try
            {
                _logger.LogInformation("Processing Telnyx webhook for MessageId: {MessageId}", webhook.MessageId);

                // Telnyx webhook processing logic will be implemented here
                // This will update the SMS status in the database

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process Telnyx webhook for MessageId: {MessageId}", webhook.MessageId);
                return false;
            }
        }

        private static SmsStatus MapTelnyxStatusToSmsStatus(string? status)
        {
            return status?.ToLower() switch
            {
                "queued" => SmsStatus.Pending,
                "sent" => SmsStatus.Sent,
                "delivered" => SmsStatus.Delivered,
                "delivery_failed" => SmsStatus.Failed,
                "failed" => SmsStatus.Failed,
                _ => SmsStatus.Pending
            };
        }
    }
}