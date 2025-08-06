// SmsGateway.Api/Controllers/SmsController.cs
using Microsoft.AspNetCore.Mvc;
using SmsGateway.Core.Interfaces;
using SmsGateway.Core.Models;
using SmsGateway.Data.Repositories;
using SmsGateway.Data.Models;

namespace SmsGateway.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SmsController : ControllerBase
    {
        private readonly ISmsService _smsService;
        private readonly ISmsRepository _smsRepository;
        private readonly ILogger<SmsController> _logger;

        public SmsController(
            ISmsService smsService, 
            ISmsRepository smsRepository,
            ILogger<SmsController> logger)
        {
            _smsService = smsService;
            _smsRepository = smsRepository;
            _logger = logger;
        }

        [HttpPost("send")]
        public async Task<ActionResult<SmsResponse>> SendSms([FromBody] SmsRequest request)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                // Send SMS via Core Service
                var response = await _smsService.SendSmsAsync(request);

                // Save to Database
                var smsLog = new SmsLog
                {
                    MessageId = response.MessageId,
                    JobId = request.JobId,
                    To = request.To,
                    From = request.From,
                    Message = request.Message,
                    Provider = request.Provider,
                    TargetOperator = request.TargetOperator,
                    Status = response.Status,
                    CreatedAt = DateTime.UtcNow,
                    ResponseTime = response.ResponseTime,
                    ErrorMessage = response.ErrorMessage,
                    Cost = response.Cost,
                    Currency = response.Currency,
                    Metadata = request.Metadata
                };

                await _smsRepository.InsertSmsLogAsync(smsLog);
                _logger.LogInformation("SMS log saved to database for MessageId: {MessageId}", response.MessageId);

                if (response.IsSuccess)
                {
                    return Ok(response);
                }
                else
                {
                    return BadRequest(response);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send SMS");
                return StatusCode(500, new { Error = "Internal server error" });
            }
        }

        [HttpGet("history")]
        public async Task<ActionResult<List<SmsResponse>>> GetSmsHistory(
            [FromQuery] string? phoneNumber = null,
            [FromQuery] int skip = 0,
            [FromQuery] int take = 50)
        {
            try
            {
                if (take > 100) take = 100; // Limit max results
                
                var logs = await _smsRepository.GetSmsLogsAsync(phoneNumber, skip, take);
                
                var history = logs.Select(log => new SmsResponse
                {
                    MessageId = log.MessageId,
                    IsSuccess = log.Status == Core.Enums.SmsStatus.Delivered || log.Status == Core.Enums.SmsStatus.Sent,
                    Status = log.Status,
                    Provider = log.Provider,
                    TargetOperator = log.TargetOperator,
                    JobId = log.JobId,
                    CreatedAt = log.CreatedAt,
                    ResponseTime = log.ResponseTime,
                    ErrorMessage = log.ErrorMessage,
                    Cost = log.Cost,
                    Currency = log.Currency
                }).ToList();

                return Ok(history);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get SMS history");
                return StatusCode(500, new { Error = "Internal server error" });
            }
        }
    }
}