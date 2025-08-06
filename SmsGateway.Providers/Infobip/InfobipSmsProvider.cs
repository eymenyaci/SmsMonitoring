// SmsGateway.Providers/Infobip/InfobipSmsProvider.cs
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;
using SmsGateway.Providers.Infobip.Models;

namespace SmsGateway.Providers.Infobip
{
    public class InfobipSmsProvider : ISmsProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<InfobipSmsProvider> _logger;
        private readonly InfobipConfiguration _configuration;

        public string ProviderName => "Infobip";

        public InfobipSmsProvider(
            HttpClient httpClient, 
            ILogger<InfobipSmsProvider> logger,
            InfobipConfiguration configuration)
        {
            _httpClient = httpClient;
            _logger = logger;
            _configuration = configuration;
            
            // Set authorization header
            _httpClient.DefaultRequestHeaders.Authorization = 
                new System.Net.Http.Headers.AuthenticationHeaderValue("App", _configuration.ApiKey);
        }

        public async Task<SmsResponse> SendSmsAsync(SmsRequest request)
        {
            var startTime = DateTime.UtcNow;
            
            try
            {
                var infobipRequest = new InfobipSmsRequest
                {
                    Messages = new List<InfobipMessage>
                    {
                        new InfobipMessage
                        {
                            From = _configuration.From,
                            Destinations = new List<InfobipDestination>
                            {
                                new InfobipDestination { To = request.To }
                            },
                            Text = request.Message,
                            NotifyUrl = _configuration.WebhookUrl,
                            NotifyContentType = _configuration.NotifyContentType,
                            CallbackData = request.JobId
                        }
                    }
                };

                var json = JsonSerializer.Serialize(infobipRequest);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                _logger.LogInformation("Sending SMS via Infobip to {PhoneNumber}", request.To);

                var response = await _httpClient.PostAsync(_configuration.ApiUrl, content);
                var responseContent = await response.Content.ReadAsStringAsync();
                var responseTime = DateTime.UtcNow - startTime;

                if (response.IsSuccessStatusCode)
                {
                    var infobipResponse = JsonSerializer.Deserialize<InfobipSmsResponse>(responseContent);
                    var message = infobipResponse?.Messages?.FirstOrDefault();

                    if (message != null)
                    {
                        _logger.LogInformation("SMS sent successfully via Infobip. MessageId: {MessageId}", message.MessageId);

                        return new SmsResponse
                        {
                            MessageId = message.MessageId,
                            IsSuccess = true,
                            Status = MapInfobipStatusToSmsStatus(message.Status),
                            Provider = ProviderType.Infobip,
                            TargetOperator = request.TargetOperator,
                            JobId = request.JobId,
                            ResponseTime = responseTime
                        };
                    }
                }

                _logger.LogError("Failed to send SMS via Infobip. Status: {StatusCode}, Response: {Response}", 
                    response.StatusCode, responseContent);

                return new SmsResponse
                {
                    MessageId = string.Empty,
                    IsSuccess = false,
                    Status = SmsStatus.Failed,
                    Provider = ProviderType.Infobip,
                    TargetOperator = request.TargetOperator,
                    JobId = request.JobId,
                    ErrorMessage = $"HTTP {response.StatusCode}: {responseContent}",
                    ResponseTime = responseTime
                };
            }
            catch (Exception ex)
            {
                var responseTime = DateTime.UtcNow - startTime;
                _logger.LogError(ex, "Exception occurred while sending SMS via Infobip to {PhoneNumber}", request.To);

                return new SmsResponse
                {
                    MessageId = string.Empty,
                    IsSuccess = false,
                    Status = SmsStatus.Failed,
                    Provider = ProviderType.Infobip,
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
                _logger.LogInformation("Processing Infobip webhook for MessageId: {MessageId}", webhook.MessageId);

                // Infobip webhook processing logic will be implemented here
                // This will update the SMS status in the database

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process Infobip webhook for MessageId: {MessageId}", webhook.MessageId);
                return false;
            }
        }

        private static SmsStatus MapInfobipStatusToSmsStatus(InfobipStatus status)
        {
            return status.GroupName?.ToUpper() switch
            {
                "PENDING" => SmsStatus.Pending,
                "DELIVERED" => SmsStatus.Delivered,
                "UNDELIVERED" => SmsStatus.Failed,
                "EXPIRED" => SmsStatus.Failed,
                "REJECTED" => SmsStatus.Rejected,
                _ => SmsStatus.Pending
            };
        }
    }
}