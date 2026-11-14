using MongoDB.Bson;
using Proxar.IdGenerator;
using Proxar.MongoDBExtension.Interfaces;
using Proxar.ServiceCore;
using Proxar.Tasks;

namespace Proxar.MongoDBExtension;
//global using DataBaseDataType = (int, string, string, long, BsonDocument?, EntitySave);


internal partial class MongoDBService : ServiceBase
{
    private Dictionary<int, DatabaseCommandScheduler> databaseSchedulerKeyValuePairs = new();
    private Int64IdGenerator int64IdGenerator = new Int64IdGenerator();

    [ServiceMethod(1)]
    [ServiceMethodAction(true)]
    private void ReceiveSaveData(List<DataBaseDataType> saveDataList)
    {
        foreach (var saveData in saveDataList)
        {
            var (databaseConfigId, collectionName, id, data, entitySave) = saveData;
            var databaseStorage = GetDatabaseCommandScheduler(databaseConfigId);
            var cmd = new DatabaseCommand(databaseConfigId, collectionName, id, data, entitySave, int64IdGenerator.NewId());
            databaseStorage.Enter(cmd).Coroutine();
        }
    }


    [ServiceMethod(2)]
    [ServiceMethodAction(true)]
    private async ZFTask<bool> Query(ushort databaseConfigId, string collectionName, long id,
        Func<BsonDocument, IMongoDocument> DeserializeFunc, RefResult<IMongoDocument> refResult)
    {
        var resultTask = ZFTask<IMongoDocument?>.CreateZFTask();
        var cmd = new DatabaseCommand(databaseConfigId, collectionName, id, null, DatabaseCommandType.Query, int64IdGenerator.NewId())
        {
            QueryResultCallBack = this.CreateDeserializeAndReplyDelegate(DeserializeFunc, resultTask),
        };
        var databaseCommandScheduler = GetDatabaseCommandScheduler(databaseConfigId);
        databaseCommandScheduler.Enter(cmd).Coroutine();

        var res = await resultTask;
        refResult.Value = res;
        return true;
    }

    private object CreateDeserializeAndReplyDelegate(
        Func<BsonDocument, IMongoDocument> DeserializeFunc,
        ZFTask<IMongoDocument?> task
        )
    {
        Action<BsonDocument> action = (bsonElements) =>
        {
            if (bsonElements == null)
            {
                task.SetResult(null);
                return;
            }

            var res = DeserializeFunc?.Invoke(bsonElements);
            task.SetResult(res);
        };
        return action;
    }

    private DatabaseCommandScheduler GetDatabaseCommandScheduler(ushort databaseConfigId)
    {
        var succ = databaseSchedulerKeyValuePairs!.TryGetValue(databaseConfigId, out var databaseCommandScheduler);
        if (!succ)
        {
            databaseSchedulerKeyValuePairs[databaseConfigId] = new DatabaseCommandScheduler(databaseConfigId);
            databaseCommandScheduler = databaseSchedulerKeyValuePairs[databaseConfigId];
        }
        return databaseCommandScheduler!;
    }

    [ServiceMethod(11)]
    private async ZFTask<List<long>?> QueryCollectionAllId(ushort databaseConfigId, string collectionName)
    {
        var databaseCommandScheduler = GetDatabaseCommandScheduler(databaseConfigId);
        if (databaseCommandScheduler == null)
        {
            return null;
        }
        var task = ZFTask<List<long>>.CreateZFTask();
        var cmd = new DatabaseCommand(databaseConfigId, collectionName, 0,
            null, DatabaseCommandType.QueryDocumentId, int64IdGenerator.NewId())
        {
            QueryResultCallBack = (List<long> idResults) => QueryCollectionAllId2(task, idResults)
        };
        databaseCommandScheduler.Enter(cmd).Coroutine();

        var result = await task;
        return result;
    }

    private void QueryCollectionAllId2(ZFTask<List<long>> task, List<long> idResults)
    {
        task.SetResult(idResults);
    }
}