using MongoDB.Driver;
using SmsGateway.Data.Models;

namespace SmsGateway.Data.Context
{
    public class MongoContext
    {
        private readonly IMongoDatabase _database;
        
        public MongoContext(string connectionString, string databaseName)
        {
            var client = new MongoClient(connectionString);
            _database = client.GetDatabase(databaseName);
        }
        
        public IMongoCollection<SmsLog> SmsLogs => _database.GetCollection<SmsLog>("smsLogs");
        
        public IMongoCollection<TestJobLog> TestJobLogs => _database.GetCollection<TestJobLog>("testJobLogs");
    }
}