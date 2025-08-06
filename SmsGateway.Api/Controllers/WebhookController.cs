// SmsGateway.Api/Controllers/WebhookController.cs
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Models;
using SmsGateway.Core.Enums;
using SmsGateway.Data.Repositories;
using SmsGateway.Providers.Infobip.Models;
using SmsGateway.Providers.Telnyx.Models;

namespace SmsGateway.Api.Controllers
{
    [ApiController]
    [Route("api/webhook")]
    public class WebhookController : ControllerBase
    {
        private readonly ISmsService _smsService;
        private readonly ISmsRepository _smsRepository;
        private readonly ITestJobRepository _testJobRepository;
        private readonly ILogger<WebhookController> _logger;

        public WebhookController(
            ISmsService smsService, 
            ISmsRepository smsRepository,
            ITestJobRepository testJobRepository,
            ILogger<WebhookController> logger)
        {
            _smsService = smsService;
            _smsRepository = smsRepository;
            _testJobRepository = testJobRepository;
            _logger = logger;
        }

        [HttpPost("infobip")]
        public async Task<ActionResult> InfobipWebhook([FromBody] JsonElement body)
        {
            try
            {
                _logger.LogInformation("Received Infobip webhook: {Body}", body.ToString());

                var infobipWebhook = JsonSerializer.Deserialize<InfobipWebhook>(body.ToString());
                
                if (infobipWebhook?.Results != null)
                {
                    foreach (var result in infobipWebhook.Results)
                    {
                        // Map Infobip status to our SMS status
                        var smsStatus = MapInfobipStatusToSmsStatus(result.Status);
                        
                        // Update SMS status in database
                        var updated = await _smsRepository.UpdateSmsStatusAsync(
                            result.MessageId,
                            smsStatus,
                            result.Error?.Description,
                            result.DoneAt
                        );

                        if (updated)
                        {
                            _logger.LogInformation("Updated SMS status for MessageId: {MessageId} to {Status}", 
                                result.MessageId, smsStatus);

                            // Update job log if this SMS belongs to a job
                            await UpdateJobLogDeliveryCount(result.MessageId, smsStatus);
                        }
                        else
                        {
                            _logger.LogWarning("Could not find SMS record for MessageId: {MessageId}", 
                                result.MessageId);
                        }

                        // Also update the webhook data in the record
                        var smsLog = await _smsRepository.GetSmsLogByMessageIdAsync(result.MessageId);
                        if (smsLog != null)
                        {
                            // You can add webhook data update here if needed
                            _logger.LogInformation("Infobip webhook processed for MessageId: {MessageId}, Status: {Status}, Cost: {Cost} {Currency}", 
                                result.MessageId, result.Status.GroupName, result.Price.PricePerMessage, result.Price.Currency);
                        }
                    }
                }

                return Ok(new { Message = "Webhook processed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process Infobip webhook");
                return StatusCode(500, new { Error = "Internal server error" });
            }
        }

        [HttpPost("telnyx")]
        public async Task<ActionResult> TelnyxWebhook([FromBody] JsonElement body)
        {
            try
            {
                _logger.LogInformation("Received Telnyx webhook: {Body}", body.ToString());

                var telnyxWebhook = JsonSerializer.Deserialize<TelnyxWebhook>(body.ToString());
                
                if (telnyxWebhook?.Data?.Payload != null)
                {
                    var payload = telnyxWebhook.Data.Payload;
                    var toInfo = payload.To?.FirstOrDefault();
                    
                    // Map Telnyx status to our SMS status
                    var smsStatus = MapTelnyxStatusToSmsStatus(toInfo?.Status);
                    
                    // Determine delivered date based on event type
                    DateTime? deliveredAt = null;
                    if (telnyxWebhook.Data.EventType == "message.finalized" && 
                        toInfo?.Status?.ToLower() == "delivered")
                    {
                        deliveredAt = payload.CompletedAt ?? telnyxWebhook.Data.OccurredAt;
                    }

                    // Update SMS status in database
                    var updated = await _smsRepository.UpdateSmsStatusAsync(
                        payload.Id,
                        smsStatus,
                        null, // Telnyx doesn't provide error message in webhook
                        deliveredAt
                    );

                    if (updated)
                    {
                        _logger.LogInformation("Updated SMS status for MessageId: {MessageId} to {Status}", 
                            payload.Id, smsStatus);

                        // Update job log if this SMS belongs to a job
                        await UpdateJobLogDeliveryCount(payload.Id, smsStatus);
                    }
                    else
                    {
                        _logger.LogWarning("Could not find SMS record for MessageId: {MessageId}", 
                            payload.Id);
                    }

                    _logger.LogInformation("Telnyx webhook processed for MessageId: {MessageId}, EventType: {EventType}, Status: {Status}, Carrier: {Carrier}", 
                        payload.Id, telnyxWebhook.Data.EventType, toInfo?.Status, toInfo?.Carrier);
                }

                return Ok(new { Message = "Webhook processed successfully" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process Telnyx webhook");
                return StatusCode(500, new { Error = "Internal server error" });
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

        private async Task UpdateJobLogDeliveryCount(string messageId, SmsStatus newStatus)
        {
            try
            {
                // Get SMS log to find job ID
                var smsLog = await _smsRepository.GetSmsLogByMessageIdAsync(messageId);
                if (smsLog == null) return;

                // Use reflection to get JobId from the SMS log
                var smsLogType = smsLog.GetType();
                var jobIdProp = smsLogType.GetProperty("JobId");
                var jobId = jobIdProp?.GetValue(smsLog)?.ToString();

                if (string.IsNullOrEmpty(jobId)) return;

                // Get the test job log
                var testJobLog = await _testJobRepository.GetTestJobLogByJobIdAsync(jobId);
                if (testJobLog == null) return;

                // Get all SMS logs for this job to recalculate counts
                var allJobSmsLogs = await _smsRepository.GetSmsLogsByJobIdAsync(jobId);
                
                // Count delivered and failed messages
                int deliveredCount = 0;
                int failedCount = 0;

                foreach (var jobSmsLog in allJobSmsLogs)
                {
                    var statusProp = jobSmsLog.GetType().GetProperty("Status");
                    var status = statusProp?.GetValue(jobSmsLog)?.ToString();
                    
                    if (status == "Delivered")
                        deliveredCount++;
                    else if (status == "Failed")
                        failedCount++;
                }

                // Update test job log counts
                testJobLog.TotalDelivered = deliveredCount;
                testJobLog.TotalFailed = failedCount;

                // Update provider results within the job
                foreach (var providerResult in testJobLog.ProviderResults)
                {
                    providerResult.Delivered = 0;
                    providerResult.Failed = 0;

                    foreach (var operatorResult in providerResult.OperatorResults)
                    {
                        // Find the SMS log for this operator result
                        var matchingSms = allJobSmsLogs.FirstOrDefault(sms =>
                        {
                            var msgIdProp = sms.GetType().GetProperty("MessageId");
                            var msgId = msgIdProp?.GetValue(sms)?.ToString();
                            return msgId == operatorResult.MessageId;
                        });

                        if (matchingSms != null)
                        {
                            var statusProp = matchingSms.GetType().GetProperty("Status");
                            var status = statusProp?.GetValue(matchingSms)?.ToString();
                            
                            operatorResult.Status = Enum.Parse<SmsStatus>(status ?? "Pending");
                            
                            if (status == "Delivered")
                                providerResult.Delivered++;
                            else if (status == "Failed")
                                providerResult.Failed++;
                        }
                    }
                }

                // Save updated test job log
                await _testJobRepository.UpdateTestJobLogAsync(testJobLog);

                _logger.LogInformation("🔄 Updated job {JobId} delivery counts: Delivered={Delivered}, Failed={Failed}", 
                    jobId, deliveredCount, failedCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update job log delivery count for MessageId: {MessageId}", messageId);
            }
        }

        [HttpGet("test")]
        public ActionResult TestWebhook()
        {
            _logger.LogInformation("Webhook test endpoint called");
            return Ok(new { 
                Message = "Webhook endpoint is working",
                Timestamp = DateTime.UtcNow,
                Endpoints = new
                {
                    Infobip = "/api/webhook/infobip",
                    Telnyx = "/api/webhook/telnyx"
                }
            });
        }
    }
}