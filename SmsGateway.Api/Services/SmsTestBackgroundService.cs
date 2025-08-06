// SmsGateway.Api/Services/SmsTestBackgroundService.cs
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;
using SmsGateway.Data.Repositories;
using SmsGateway.Data.Models;

namespace SmsGateway.Api.Services
{
    public class SmsTestBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _serviceScopeFactory;
        private readonly ILogger<SmsTestBackgroundService> _logger;
        private readonly TimeSpan _checkInterval = TimeSpan.FromMinutes(1);

        public SmsTestBackgroundService(
            IServiceScopeFactory serviceScopeFactory,
            ILogger<SmsTestBackgroundService> logger)
        {
            _serviceScopeFactory = serviceScopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("SMS Test Background Service started");

            // Wait 30 seconds for app to fully start
            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

            DateTime? lastExecutionTime = null;

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceScopeFactory.CreateScope();
                    var testJobService = scope.ServiceProvider.GetRequiredService<ITestJobService>();
                    
                    // Get current configuration
                    var config = await testJobService.GetConfigurationAsync();
                    
                    if (!config.IsActive)
                    {
                        _logger.LogDebug("Test job is disabled, skipping execution");
                        await Task.Delay(_checkInterval, stoppingToken);
                        continue;
                    }

                    var intervalMinutes = config.IntervalMinutes;
                    var now = DateTime.UtcNow;

                    // Check if it's time to run
                    bool shouldRun = lastExecutionTime == null || 
                                   (now - lastExecutionTime.Value).TotalMinutes >= intervalMinutes;

                    if (shouldRun)
                    {
                        _logger.LogInformation("🚀 Starting scheduled SMS test job (Interval: {IntervalMinutes} minutes)", intervalMinutes);
                        
                        var success = await ExecuteTestJobAsync(scope);
                        
                        if (success)
                        {
                            lastExecutionTime = now;
                            _logger.LogInformation("✅ Scheduled SMS test job completed successfully. Next run in {IntervalMinutes} minutes", intervalMinutes);
                        }
                        else
                        {
                            _logger.LogError("❌ Scheduled SMS test job failed");
                        }
                    }
                    else
                    {
                        var nextRunIn = intervalMinutes - (now - lastExecutionTime.Value).TotalMinutes;
                        _logger.LogDebug("⏰ Next SMS test job will run in {NextRunMinutes:F1} minutes", nextRunIn);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "💥 Error in SMS Test Background Service");
                }

                // Wait before next check
                await Task.Delay(_checkInterval, stoppingToken);
            }

            _logger.LogInformation("SMS Test Background Service stopped");
        }

        private async Task<bool> ExecuteTestJobAsync(IServiceScope scope)
        {
            try
            {
                var testJobService = scope.ServiceProvider.GetRequiredService<ITestJobService>();
                var smsService = scope.ServiceProvider.GetRequiredService<ISmsService>();
                var smsRepository = scope.ServiceProvider.GetRequiredService<ISmsRepository>();
                var testJobRepository = scope.ServiceProvider.GetRequiredService<ITestJobRepository>();

                var config = await testJobService.GetConfigurationAsync();
                var jobId = Guid.NewGuid().ToString();

                _logger.LogInformation("📋 Background service starting test job {JobId}", jobId);

                // Create test job log
                var testJobLog = new TestJobLog
                {
                    JobId = jobId,
                    StartedAt = DateTime.UtcNow,
                    IsCompleted = false
                };

                await testJobRepository.InsertTestJobLogAsync(testJobLog);

                var providers = new[] { ProviderType.Infobip, ProviderType.Telnyx };
                var allResults = new List<ProviderTestResult>();

                foreach (var provider in providers)
                {
                    _logger.LogInformation("🔧 Background service testing provider {Provider}", provider);
                    
                    var providerResult = new ProviderTestResult
                    {
                        Provider = provider,
                        OperatorResults = new List<OperatorTestResult>()
                    };

                    foreach (var target in config.TestTargets)
                    {
                        var message = config.TestMessage
                            .Replace("{provider}", provider.ToString())
                            .Replace("{timestamp}", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"));

                        var smsRequest = new SmsRequest
                        {
                            To = target.PhoneNumber,
                            Message = message,
                            Provider = provider,
                            TargetOperator = target.Operator,
                            JobId = jobId,
                            From = "AutoTest"
                        };

                        // Send SMS
                        var response = await smsService.SendSmsAsync(smsRequest);

                        // Save to Database
                        var smsLog = new SmsLog
                        {
                            MessageId = response.MessageId,
                            JobId = jobId,
                            To = smsRequest.To,
                            From = smsRequest.From,
                            Message = smsRequest.Message,
                            Provider = smsRequest.Provider,
                            TargetOperator = smsRequest.TargetOperator,
                            Status = response.Status,
                            CreatedAt = DateTime.UtcNow,
                            ResponseTime = response.ResponseTime,
                            ErrorMessage = response.ErrorMessage,
                            Cost = response.Cost,
                            Currency = response.Currency,
                            Metadata = smsRequest.Metadata
                        };

                        await smsRepository.InsertSmsLogAsync(smsLog);

                        var operatorResult = new OperatorTestResult
                        {
                            Operator = target.Operator,
                            PhoneNumber = target.PhoneNumber,
                            MessageId = response.MessageId,
                            Status = response.Status,
                            ResponseTime = response.ResponseTime,
                            ErrorMessage = response.ErrorMessage
                        };

                        providerResult.OperatorResults.Add(operatorResult);

                        if (response.IsSuccess)
                            providerResult.Sent++;
                        else
                            providerResult.Failed++;

                        _logger.LogInformation("📱 Background service sent SMS via {Provider} to {Operator}: {Status}", 
                            provider, target.Operator, response.Status);
                    }

                    // Calculate average response time
                    var responseTimes = providerResult.OperatorResults
                        .Where(r => r.ResponseTime.HasValue)
                        .Select(r => r.ResponseTime!.Value)
                        .ToList();

                    if (responseTimes.Any())
                    {
                        var avgTicks = (long)responseTimes.Average(t => t.Ticks);
                        providerResult.AverageResponseTime = new TimeSpan(avgTicks);
                    }

                    allResults.Add(providerResult);
                }

                // Update test job log
                testJobLog.CompletedAt = DateTime.UtcNow;
                testJobLog.IsCompleted = true;
                testJobLog.ProviderResults = allResults;
                testJobLog.TotalSent = allResults.Sum(r => r.Sent);
                testJobLog.TotalFailed = allResults.Sum(r => r.Failed);

                await testJobRepository.UpdateTestJobLogAsync(testJobLog);

                _logger.LogInformation("🎉 Background service test job {JobId} completed. Sent: {Sent}, Failed: {Failed}", 
                    jobId, testJobLog.TotalSent, testJobLog.TotalFailed);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "💥 Background service test job execution failed");
                return false;
            }
        }

        public override async Task StopAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("🛑 SMS Test Background Service is stopping");
            await base.StopAsync(stoppingToken);
        }
    }
}