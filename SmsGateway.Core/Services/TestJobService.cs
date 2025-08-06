using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;

namespace SmsGateway.Core.Services
{
    public class TestJobService : ITestJobService
    {
        private readonly ISmsService _smsService;
        private readonly ILogger<TestJobService> _logger;
        private readonly IConfiguration _configuration;

        public TestJobService(
            ISmsService smsService,
            ILogger<TestJobService> logger,
            IConfiguration configuration)
        {
            _smsService = smsService;
            _logger = logger;
            _configuration = configuration;
        }

        public async Task<bool> StartTestJobAsync()
        {
            try
            {
                var config = await GetConfigurationAsync();
                if (!config.IsActive)
                {
                    _logger.LogInformation("Test job is disabled, skipping execution");
                    return true;
                }

                var jobId = Guid.NewGuid().ToString();
                _logger.LogInformation("Starting test job {JobId}", jobId);

                var providers = new[] { ProviderType.Infobip, ProviderType.Telnyx };

                foreach (var provider in providers)
                {
                    _logger.LogInformation("Testing provider {Provider}", provider);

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
                            From = "Test"
                        };

                        var response = await _smsService.SendSmsAsync(smsRequest);

                        _logger.LogInformation("Sent SMS via {Provider} to {Operator}: {Status}", 
                            provider, target.Operator, response.Status);
                    }
                }

                _logger.LogInformation("Test job {JobId} completed", jobId);

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to execute test job");
                return false;
            }
        }

        public async Task<TestConfiguration> GetConfigurationAsync()
        {
            await Task.CompletedTask;
            
            // Read configuration from appsettings.json
            var config = new TestConfiguration();
            _configuration.GetSection("TestConfiguration").Bind(config);

            // Validate configuration
            if (config.TestTargets == null || !config.TestTargets.Any())
            {
                _logger.LogWarning("No test targets found in configuration, using defaults");
                config.TestTargets = GetDefaultTestTargets();
            }

            if (string.IsNullOrEmpty(config.TestMessage))
            {
                config.TestMessage = "SMS delivery test from {provider} at {timestamp}";
            }

            if (config.IntervalMinutes <= 0)
            {
                config.IntervalMinutes = 15;
            }

            return config;
        }

        public async Task<bool> UpdateConfigurationAsync(TestConfiguration configuration)
        {
            // TODO: Implement Consul configuration update
            // For now, just log the update
            _logger.LogInformation("Configuration update requested (not implemented yet)");
            await Task.CompletedTask;
            return true;
        }

        private List<TestTarget> GetDefaultTestTargets()
        {
            return new List<TestTarget>
            {
                new TestTarget { PhoneNumber = "+905369061574", Operator = OperatorType.Turkcell, OperatorName = "Turkcell" },
                new TestTarget { PhoneNumber = "+905512035853", Operator = OperatorType.Vodafone, OperatorName = "Vodafone" },
                new TestTarget { PhoneNumber = "+905017424776", Operator = OperatorType.TurkTelekom, OperatorName = "Türk Telekom" }
            };
        }
    }
}