
using Proxar.Core;
using Proxar.IdGenerator;
using Proxar.MongoDBExtension.Interfaces;
using System.Collections.Concurrent;
namespace Proxar.MongoDBExtension;

public class DatabaseConfigManagerSingleton : Singleton<DatabaseConfigManagerSingleton>
{
    private ConcurrentDictionary<ushort, IDatabaseConfig> databaseConfigDict = new();
    private ConcurrentDictionary<(string, string), bool> checkKeyValuePairs = new();
    private Int32IdSafeGenerator int32IdSafeGenerator = new();


    public ushort AddConfig(IDatabaseConfig config)
    {
        var key = (config.GetMongoClientUrl(), config.GetDatabaseName());
        if (checkKeyValuePairs.ContainsKey(key))
        {
            throw new Exception($"mongo url and database name repeat");
        }
        var id = (ushort)int32IdSafeGenerator.NewId();
        databaseConfigDict[id] = config;
        return id;
    }

    public IDatabaseConfig GetDatabaseConfig(ushort databaseConfigId)
    {
        return databaseConfigDict[databaseConfigId];
    }

    public bool ValidDatabaseConfig(ushort databaseConfigId)
    {
        return databaseConfigDict.ContainsKey(databaseConfigId);
    }
}