using SmsGateway.Data.Models;

namespace SmsGateway.Data.Repositories
{
    public interface ITestJobRepository
    {
        Task<string> InsertTestJobLogAsync(TestJobLog testJobLog);
        Task<bool> UpdateTestJobLogAsync(TestJobLog testJobLog);
        Task<TestJobLog?> GetTestJobLogByJobIdAsync(string jobId);
        Task<List<TestJobLog>> GetRecentTestJobLogsAsync(int count = 10);
    }
}