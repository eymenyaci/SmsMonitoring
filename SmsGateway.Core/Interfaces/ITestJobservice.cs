using SmsGateway.Core.Models;

namespace SmsGateway.Core.Interfaces
{
    public interface ITestJobService
    {
        Task<bool> StartTestJobAsync();
        Task<TestConfiguration> GetConfigurationAsync();
        Task<bool> UpdateConfigurationAsync(TestConfiguration configuration);
    }
}