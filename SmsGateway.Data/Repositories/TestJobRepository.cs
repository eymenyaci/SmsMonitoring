using MongoDB.Driver;
using SmsGateway.Data.Context;
using SmsGateway.Data.Models;

namespace SmsGateway.Data.Repositories
{
    public class TestJobRepository : ITestJobRepository
    {
        private readonly MongoContext _context;

        public TestJobRepository(MongoContext context)
        {
            _context = context;
        }

        public async Task<string> InsertTestJobLogAsync(TestJobLog testJobLog)
        {
            await _context.TestJobLogs.InsertOneAsync(testJobLog);
            return testJobLog.Id;
        }

        public async Task<bool> UpdateTestJobLogAsync(TestJobLog testJobLog)
        {
            var filter = Builders<TestJobLog>.Filter.Eq(x => x.JobId, testJobLog.JobId);
            var result = await _context.TestJobLogs.ReplaceOneAsync(filter, testJobLog);
            return result.ModifiedCount > 0;
        }

        public async Task<TestJobLog?> GetTestJobLogByJobIdAsync(string jobId)
        {
            var filter = Builders<TestJobLog>.Filter.Eq(x => x.JobId, jobId);
            return await _context.TestJobLogs.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<List<TestJobLog>> GetRecentTestJobLogsAsync(int count = 10)
        {
            return await _context.TestJobLogs
                .Find(Builders<TestJobLog>.Filter.Empty)
                .SortByDescending(x => x.StartedAt)
                .Limit(count)
                .ToListAsync();
        }
    }
}