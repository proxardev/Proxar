using MongoDB.Driver;

namespace Proxar.MongoDBExtension.Interfaces;

public interface IDatabaseConfig
{
    MongoClient GetMongoClient();
    string GetDatabaseName();

    string GetMongoClientUrl();

    int GetMaxConcurrencyCommandCount();

}