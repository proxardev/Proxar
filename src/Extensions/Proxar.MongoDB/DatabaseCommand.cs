
using MongoDB.Bson;
using Proxar.Logging;
using Proxar.MongoDBExtension.Interfaces;

namespace Proxar.MongoDBExtension;

internal class DatabaseCommand
{
    public int DatabaseConfigId { get; private set; }
    public DatabaseCommandType CommandType { get; private set; }
    public string CollectionName { get; private set; }
    public long Id { get; private set; }
    public BsonDocument? BsonElements { get; private set; }
    public long Seq { get; private set; }
    public Action<IMongoDocument>? QueryResultAction { get; set; }
    public object? QueryResultCallBack { get; set; }

    public Action? UnLockAction { get; set; }

    public DatabaseCommand(int databaseConfigId, string collectionName, long id,
        BsonDocument? bsonElements, DatabaseCommandType commandType, long seq)
    {
        this.DatabaseConfigId = databaseConfigId;
        this.CollectionName = collectionName;
        this.Id = id;
        this.BsonElements = bsonElements;
        this.CommandType = commandType;
        this.Seq = seq;
    }

    public GroupKey GetGroupKey()
    {
        return (CollectionName, Id);
    }

    public void ExecuteCallBack<T>(T args)
    {
        var action = QueryResultCallBack as Action<T>;
        if (action == null)
        {
            ProxarLogger.Error($"action type err,{QueryResultCallBack?.GetType().FullName}, target:{typeof(T).FullName}");
            return;
        }
        action.Invoke(args);
    }
}