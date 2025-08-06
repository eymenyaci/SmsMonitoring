using SmsGateway.Data.Models;
using SmsGateway.Core.Enums;

namespace SmsGateway.Data.Repositories
{
    public interface ISmsRepository
    {
        Task<string> InsertSmsLogAsync(SmsLog smsLog);
        Task<bool> UpdateSmsStatusAsync(string messageId, SmsStatus status, string? errorMessage = null, DateTime? deliveredAt = null);
        Task<SmsLog?> GetSmsLogByMessageIdAsync(string messageId);
        Task<List<SmsLog>> GetSmsLogsAsync(string? phoneNumber = null, int skip = 0, int take = 50);
        Task<List<SmsLog>> GetSmsLogsByJobIdAsync(string jobId);
    }
}