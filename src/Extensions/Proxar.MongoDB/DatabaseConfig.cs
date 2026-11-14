
using MongoDB.Driver;
using Proxar.MongoDBExtension.Interfaces;
namespace Proxar.MongoDBExtension;

public class DatabaseConfig : IDatabaseConfig
{
    public int MaxConcurrencyCommandCount { get; set; } = 0;

    private MongoClient mongoClient;
    private string url;
    private string databaseName;

    public DatabaseConfig(MongoClient mongoClient, string url, string databaseName)
    {
        this.mongoClient = mongoClient;
        this.url = url;
        this.databaseName = databaseName;
        MaxConcurrencyCommandCount = Math.Min(mongoClient.Settings.MaxConnectionPoolSize, 500);
    }

    public MongoClient GetMongoClient()
    {
        return mongoClient;
    }

    public string GetDatabaseName()
    {
        return databaseName;
    }

    public string GetMongoClientUrl()
    {
        return url;
    }

    public int GetMaxConcurrencyCommandCount()
    {
        return MaxConcurrencyCommandCount;
    }
}