using MongoDB.Bson;
using MongoDB.Driver;
using Proxar.Logging;
using Proxar.MongoDBExtension.Interfaces;
using Proxar.Tasks;

namespace Proxar.MongoDBExtension;


internal class DatabaseCommandScheduler
{
    private int executingCount = 0;
    private readonly ushort databaseConfigId;
    private Dictionary<GroupKey, Queue<DatabaseCommand>?> commands = new();
    private PriorityQueue<DatabaseCommand, long> waitScheduleQueue = new();
    private Dictionary<string, SingleThreadAsyncReaderWriterLock> collectionReadWriteLocks = new();

    internal DatabaseCommandScheduler(ushort databaseConfigId)
    {
        this.databaseConfigId = databaseConfigId;
    }

    private SingleThreadAsyncReaderWriterLock GetOrNewLock(string collectionName)
    {
        if (!collectionReadWriteLocks.TryGetValue(collectionName, out var readWriteLock))
        {
            readWriteLock = new SingleThreadAsyncReaderWriterLock();
            collectionReadWriteLocks[collectionName] = readWriteLock;
        }
        return readWriteLock;
    }

    private async ZFTask CheckWaitLock(DatabaseCommand databaseCommand)
    {
        var collectionLock = GetOrNewLock(databaseCommand.CollectionName);
        if (databaseCommand.CommandType == DatabaseCommandType.QueryDocumentId)
        {
            databaseCommand.UnLockAction = collectionLock.ExitWriteLock;
            await collectionLock.EnterWriteLockAsync();
        }
        else
        {
            databaseCommand.UnLockAction = collectionLock.ExitReadLock;
            await collectionLock.EnterReadLockAsync();
        }
    }

    public async ZFTask Enter(DatabaseCommand command)
    {
        await CheckWaitLock(command);
        var key = command.GetGroupKey();
        commands.TryGetValue(key, out var queue);
        var wait = commands.ContainsKey(key);
        if (wait)
        {
            if (queue == null)
            {
                queue = commands[key] = new();
            }
            queue.Enqueue(command);
            return;
        }


        commands[key] = null;
        if (TrySchedule(command))
        {
            return;
        }
        else
        {
            waitScheduleQueue.Enqueue(command, command.Seq);
        }
    }

    private bool TrySchedule(DatabaseCommand command)
    {
        if (executingCount >= this.GetDatabaseConfig().GetMaxConcurrencyCommandCount())
        {
            return false;
        }
        this.TrySchedule2(command).Coroutine();
        return true;
    }

    private async ZFTask TrySchedule2(DatabaseCommand command)
    {
        executingCount++;
        var id = command.Id;
        var filter = Builders<BsonDocument>.Filter.Eq("_id", command.Id);
        var collection = this.GetMongoClient()
            .GetDatabase(this.GetDatabaseName())
            .GetCollection<BsonDocument>(command.CollectionName);
        try
        {
            switch (command.CommandType)
            {
                case DatabaseCommandType.Query:
                    var cursor = await collection.FindAsync<BsonDocument>(filter);
                    var doc = await cursor.FirstOrDefaultAsync();
                    command.ExecuteCallBack(doc);
                    break;
                case DatabaseCommandType.Save:
                    await collection.ReplaceOneAsync(filter, command.BsonElements!, new ReplaceOptions { IsUpsert = true });
                    break;
                case DatabaseCommandType.Delete:
                    await collection.DeleteOneAsync(filter);
                    break;
                case DatabaseCommandType.QueryDocumentId:
                    await this.ExecuteQueryDocumentId(collection, command);
                    break;
                default:
                    throw new NotImplementedException();
            }
        }
        catch (Exception e)
        {
            ProxarLogger.Error(e, $"operate {command.CommandType} {command.CollectionName} {command.Id}");
        }
        finally
        {
            executingCount--;
            this.ReleaseAndScheduleNext(command);
        }
    }

    private async ZFTask ExecuteQueryDocumentId(IMongoCollection<BsonDocument> collection, DatabaseCommand command)
    {

        var projection = Builders<BsonDocument>.Projection.Include("_id");
        var result = await collection.Find(x => true)
            .Project(projection)
            .ToListAsync();

        var results = result?
            .Select(doc => (long)doc["_id"])
            .ToList();
        command.ExecuteCallBack(results);
    }

    private void ReleaseAndScheduleNext(DatabaseCommand command)
    {
        command.UnLockAction?.Invoke();

        var groupKey = command.GetGroupKey();
        commands.TryGetValue(groupKey, out var queue);
        if (queue == null || queue.Count == 0)
        {
            commands.Remove(groupKey);
        }
        else
        {
            var next = queue.Dequeue();
            waitScheduleQueue.Enqueue(next, next.Seq);
        }

        if (waitScheduleQueue.Count != 0)
        {
            var nextSaveCommand = waitScheduleQueue.Dequeue();
            this.TrySchedule(nextSaveCommand);
        }
    }

    private MongoClient GetMongoClient()
    {
        var config = GetDatabaseConfig();
        return config.GetMongoClient();
    }

    private string GetDatabaseName()
    {
        var config = GetDatabaseConfig();
        return config.GetDatabaseName();
    }

    private IDatabaseConfig GetDatabaseConfig()
    {
        var config = DatabaseConfigManagerSingleton.Instance
            .GetDatabaseConfig(this.databaseConfigId);
        return config;
    }

}