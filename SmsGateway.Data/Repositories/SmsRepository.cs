using MongoDB.Driver;
using SmsGateway.Data.Context;
using SmsGateway.Data.Models;
using SmsGateway.Core.Enums;

namespace SmsGateway.Data.Repositories
{
    public class SmsRepository : ISmsRepository
    {
        private readonly MongoContext _context;

        public SmsRepository(MongoContext context)
        {
            _context = context;
        }

        public async Task<string> InsertSmsLogAsync(SmsLog smsLog)
        {
            await _context.SmsLogs.InsertOneAsync(smsLog);
            return smsLog.Id;
        }

        public async Task<bool> UpdateSmsStatusAsync(string messageId, SmsStatus status, string? errorMessage = null, DateTime? deliveredAt = null)
        {
            var filter = Builders<SmsLog>.Filter.Eq(x => x.MessageId, messageId);
            var updateBuilder = Builders<SmsLog>.Update
                .Set(x => x.Status, status)
                .Set(x => x.UpdatedAt, DateTime.UtcNow);

            if (!string.IsNullOrEmpty(errorMessage))
                updateBuilder = updateBuilder.Set(x => x.ErrorMessage, errorMessage);

            if (deliveredAt.HasValue)
                updateBuilder = updateBuilder.Set(x => x.DeliveredAt, deliveredAt.Value);

            var result = await _context.SmsLogs.UpdateOneAsync(filter, updateBuilder);
            return result.ModifiedCount > 0;
        }

        public async Task<SmsLog?> GetSmsLogByMessageIdAsync(string messageId)
        {
            var filter = Builders<SmsLog>.Filter.Eq(x => x.MessageId, messageId);
            return await _context.SmsLogs.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<List<SmsLog>> GetSmsLogsAsync(string? phoneNumber = null, int skip = 0, int take = 50)
        {
            var filterBuilder = Builders<SmsLog>.Filter;
            var filter = filterBuilder.Empty;

            if (!string.IsNullOrEmpty(phoneNumber))
                filter = filterBuilder.Eq(x => x.To, phoneNumber);

            return await _context.SmsLogs
                .Find(filter)
                .SortByDescending(x => x.CreatedAt)
                .Skip(skip)
                .Limit(take)
                .ToListAsync();
        }

        public async Task<List<SmsLog>> GetSmsLogsByJobIdAsync(string jobId)
        {
            var filter = Builders<SmsLog>.Filter.Eq(x => x.JobId, jobId);
            return await _context.SmsLogs
                .Find(filter)
                .SortByDescending(x => x.CreatedAt)
                .ToListAsync();
        }
    }
}
