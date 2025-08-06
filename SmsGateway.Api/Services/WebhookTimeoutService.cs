// SmsGateway.Api/Services/WebhookTimeoutService.cs
using SmsGateway.Core.Enums;
using SmsGateway.Data.Repositories;

namespace SmsGateway.Api.Services
{
    public class WebhookTimeoutService : BackgroundService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<WebhookTimeoutService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(10); // Check every 10 seconds
        private readonly TimeSpan _webhookTimeout = TimeSpan.FromSeconds(30); // 30 seconds timeout

        public WebhookTimeoutService(
            IServiceScopeFactory serviceScopeFactory,
            ILogger<WebhookTimeoutService> logger)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("⏰ Webhook Timeout Service started (Timeout: {TimeoutSeconds} seconds)", 
                _webhookTimeout.TotalSeconds);

            // Wait a bit before starting
            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndUpdateTimeoutMessages();
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "💥 Error in Webhook Timeout Service");
                }

                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("⏰ Webhook Timeout Service stopped");
        }

        private async Task CheckAndUpdateTimeoutMessages()
        {
            using var scope = _serviceScopeFactory.CreateScope();
            var smsRepository = scope.ServiceProvider.GetRequiredService<ISmsRepository>();

            try
            {
                // Get SMS messages that are still Pending or Sent and older than timeout
                var cutoffTime = DateTime.UtcNow.Subtract(_webhookTimeout);
                var recentMessages = await smsRepository.GetSmsLogsAsync(null, 0, 500);

                int timeoutCount = 0;

                foreach (var msg in recentMessages)
                {
                    try
                    {
                        // Use reflection to safely get properties
                        var msgType = msg.GetType();
                        var statusProp = msgType.GetProperty("Status");
                        var createdAtProp = msgType.GetProperty("CreatedAt");
                        var messageIdProp = msgType.GetProperty("MessageId");
                        var providerProp = msgType.GetProperty("Provider");
                        
                        if (statusProp?.GetValue(msg) == null || 
                            createdAtProp?.GetValue(msg) == null || 
                            messageIdProp?.GetValue(msg) == null) 
                            continue;

                        var status = statusProp.GetValue(msg)!.ToString();
                        var createdAt = (DateTime)createdAtProp.GetValue(msg)!;
                        var messageId = messageIdProp.GetValue(msg)!.ToString();
                        var provider = providerProp?.GetValue(msg)?.ToString() ?? "Unknown";
                        
                        // Check if message is timed out
                        if (!string.IsNullOrEmpty(messageId) && 
                            createdAt <= cutoffTime &&
                            (status == "Pending" || status == "Sent"))
                        {
                            var messageAge = DateTime.UtcNow.Subtract(createdAt);
                            
                            // Mark as failed due to webhook timeout
                            var updated = await smsRepository.UpdateSmsStatusAsync(
                                messageId,
                                SmsStatus.Failed,
                                $"Webhook timeout after {_webhookTimeout.TotalSeconds} seconds. No delivery confirmation received.",
                                null
                            );

                            if (updated)
                            {
                                timeoutCount++;
                                _logger.LogWarning("⏳ Message {MessageId} marked as FAILED due to webhook timeout (Provider: {Provider}, Age: {AgeSeconds}s)", 
                                    messageId, provider, (int)messageAge.TotalSeconds);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing message for timeout check");
                        continue;
                    }
                }

                if (timeoutCount > 0)
                {
                    _logger.LogInformation("🔍 Marked {Count} messages as FAILED due to webhook timeout", timeoutCount);
                }
                else
                {
                    _logger.LogDebug("✅ No timed out messages found");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Error checking timeout messages");
            }
        }

        // Remove the separate method since we're doing it inline now

        public override async Task StopAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🛑 Webhook Timeout Service is stopping");
            await base.StopAsync(stoppingToken);
        }
    }
}