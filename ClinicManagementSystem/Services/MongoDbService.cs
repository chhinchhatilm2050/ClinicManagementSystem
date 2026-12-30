using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace ClinicManagementSystem.Services
{
    public class MongoDbSettings
    {
        public string ConnectionString { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;
    }

    public class MongoDbService
    {
        public IMongoClient Client { get; }
        public IMongoDatabase Database { get; }

        public MongoDbService(IOptions<MongoDbSettings> settings)
        {
            var config = settings.Value;
            Client = new MongoClient(config.ConnectionString);
            Database = Client.GetDatabase(config.DatabaseName); 
        }

        public IMongoCollection<T> GetCollection<T>(string collectionName)
        {
            return Database.GetCollection<T>(collectionName);
        }
    }
}
