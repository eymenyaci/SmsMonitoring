// SmsGateway.Api/Controllers/TestJobController.cs
using Microsoft.AspNetCore.Mvc;
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;
using SmsGateway.Data.Repositories;
using SmsGateway.Data.Models;

namespace SmsGateway.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestJobController : ControllerBase
    {
        private readonly ITestJobService _testJobService;
        private readonly ISmsService _smsService;
        private readonly ISmsRepository _smsRepository;
        private readonly ITestJobRepository _testJobRepository;
        private readonly ILogger<TestJobController> _logger;

        public TestJobController(
            ITestJobService testJobService,
            ISmsService smsService,
            ISmsRepository smsRepository,
            ITestJobRepository testJobRepository,
            ILogger<TestJobController> logger)
        {
            _testJobService = testJobService;
            _smsService = smsService;
            _smsRepository = smsRepository;
            _testJobRepository = testJobRepository;
            _logger = logger;
        }

        [HttpPost("start")]
        public async Task<ActionResult> StartTestJob()
        {
            try
            {
                var config = await _testJobService.GetConfigurationAsync();
                if (!config.IsActive)
                {
                    _logger.LogInformation("Test job is disabled, skipping execution");
                    return Ok(new { Message = "Test job is disabled" });
                }

                var jobId = Guid.NewGuid().ToString();
                _logger.LogInformation("Starting test job {JobId}", jobId);

                // Create test job log
                var testJobLog = new TestJobLog
                {
                    JobId = jobId,
                    StartedAt = DateTime.UtcNow,
                    IsCompleted = false
                };

                await _testJobRepository.InsertTestJobLogAsync(testJobLog);

                var providers = new[] { ProviderType.Infobip, ProviderType.Telnyx };
                var allResults = new List<ProviderTestResult>();

                foreach (var provider in providers)
                {
                    _logger.LogInformation("Testing provider {Provider}", provider);
                    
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
                            From = "Test"
                        };

                        // Send SMS
                        var response = await _smsService.SendSmsAsync(smsRequest);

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

                        await _smsRepository.InsertSmsLogAsync(smsLog);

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

                        _logger.LogInformation("Sent SMS via {Provider} to {Operator}: {Status}", 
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

                await _testJobRepository.UpdateTestJobLogAsync(testJobLog);

                _logger.LogInformation("Test job {JobId} completed. Sent: {Sent}, Failed: {Failed}", 
                    jobId, testJobLog.TotalSent, testJobLog.TotalFailed);

                return Ok(new { 
                    Message = "Test job completed successfully",
                    JobId = jobId,
                    TotalSent = testJobLog.TotalSent,
                    TotalFailed = testJobLog.TotalFailed,
                    Results = allResults
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to start test job");
                return StatusCode(500, new { Error = "Internal server error" });
            }
        }

        [HttpGet("configuration")]
        public async Task<ActionResult<TestConfiguration>> GetConfiguration()
        {
            try
            {
                var config = await _testJobService.GetConfigurationAsync();
                return Ok(config);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get test configuration");
                return StatusCode(500, new { Error = "Internal server error" });
            }
        }

        [HttpPut("configuration")]
        public async Task<ActionResult> UpdateConfiguration([FromBody] TestConfiguration configuration)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var result = await _testJobService.UpdateConfigurationAsync(configuration);
                
                if (result)
                {
                    return Ok(new { Message = "Configuration updated successfully" });
                }
                else
                {
                    return BadRequest(new { Error = "Failed to update configuration" });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update test configuration");
                return StatusCode(500, new { Error = "Internal server error" });
            }
        }

        [HttpGet("history")]
        public async Task<ActionResult> GetTestJobHistory([FromQuery] int count = 10)
        {
            try
            {
                var logs = await _testJobRepository.GetRecentTestJobLogsAsync(count);
                return Ok(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get test job history");
                return StatusCode(500, new { Error = "Internal server error" });
            }
        }
    }
}