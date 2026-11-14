using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Attributes;
using Proxar.MongoDBExtension.Interfaces;
using Proxar.ServiceCore;
using Proxar.Tasks;

namespace Proxar.MongoDBExtension;


public class DBEntityManager : IMongoDocumentContainer
{
    [BsonIgnore]
    private Dictionary<long, List<ZFTask<IMongoDocument?>>>? loadingChild;
    [BsonIgnore]
    private Dictionary<Type, List<ZFTask<IMongoDocument?>>>? loadingComponent;
    private Dictionary<long, IMongoDocument> mongoDocMaps = new Dictionary<long, IMongoDocument>();

    private void EnsureInitLoading()
    {
        if (loadingChild != null)
        {
            return;
        }
        loadingChild = new();
    }

    public T? GetChild<T>(long id) where T : class, IMongoDocument
    {
        var succ = mongoDocMaps.TryGetValue(id, out var result);
        if (!succ)
        {
            return null;
        }
        return result as T;
    }

    private void SetChild(IMongoDocument mongoDocument)

    {
        mongoDocMaps[mongoDocument.GetDocId()] = mongoDocument;
    }

    private async ZFTask<T?> WaitLoadChildTask<T>(long id)
        where T : class, IMongoDocument
    {
        EnsureInitLoading();
        var task = ZFTask<IMongoDocument?>.CreateZFTask();
        if (!loadingChild!.ContainsKey(id))
        {
            loadingChild[id] = new();
        }
        loadingChild[id].Add(task);
        var res = await task;
        return res as T;
    }

    public async ZFTask<T?> LoadChild<T>(long id)
        where T : class, IMongoDocument
    {
        var child = this.GetChild<T>(id);
        if (child != null)
        {
            return child;
        }
        EnsureInitLoading();
        var waitLoad = loadingChild!.ContainsKey(id);
        var task = WaitLoadChildTask<T>(id);
        if (!waitLoad)
        {
            this.AsyncLoadDocument<T>(id, OnLoadDBChildFinish<T>).Coroutine();
        }
        return await task;
    }

    private void OnLoadDBChildFinish<T>(long id, IMongoDocument res)
        where T : class, IMongoDocument
    {
        if (res != null)
        {
            this.SetChild(res);
        }
        if (loadingChild!.TryGetValue(id, out var tasks))
        {
            loadingChild!.Remove(id);
            tasks?.SafeSetResult(res);
        }
    }

    public async ZFTask LoadAllDBChild<T>()
        where T : class, IMongoDocument
    {
        var mongoDBServiceId = Service.GetUniqueService<MongoDBService>();

        var mongoDBServiceProxy = Service.GetServiceProxy<MongoDBServiceProxy>(mongoDBServiceId);
        var idList = await mongoDBServiceProxy.QueryCollectionAllId(this.GetDatabaseConfigId(), typeof(T).Name);
        if (idList != null)
        {
            var taskList = new List<ZFTask<T?>>();
            foreach (var id in idList)
            {
                var task = this.LoadChild<T>(id);
                taskList.Add(task);
            }
            await TaskHelper.WhenAll(taskList);
        }
    }

    private static IMongoDocument Deserialize<T>(BsonDocument bsonElements)
        where T : class, IMongoDocument
    {
        var res = BsonSerializer.Deserialize<T>(bsonElements) as IMongoDocument;
        return res;
    }

    ///// <summary>
    ///// 从数据库加载组件
    ///// </summary>
    ///// <typeparam name="T"></typeparam>
    ///// <returns></returns>
    //public async ZFTask<T?> LoadComponentFromDB<T>()
    //    where T : EntityBase, IMongoDocument
    //{
    //    var component = this.GetComponent<T>();
    //    if (component != null)
    //    {
    //        return component;
    //    }
    //    var type = typeof(T);
    //    EnsureInitComponentLoading();
    //    var waitLoad = loadingComponent!.ContainsKey(type);
    //    var task = WaitLoadComponentTask<T>();
    //    if (!waitLoad)
    //    {
    //        this.AsyncLoadDocument<T>(this.Id, OnLoadDBComponentFinish<T>).Coroutine();
    //    }
    //    return await task;
    //}

    private async ZFTask AsyncLoadDocument<T>(long id, Action<long, IMongoDocument> callback)
        where T : class, IMongoDocument
    {
        var func = Deserialize<T>;
        var mongoDBServiceId = Service.GetUniqueService<MongoDBService>();
        var mongoDBServiceProxy = Service.GetServiceProxy<MongoDBServiceProxy>(mongoDBServiceId);
        var refResult = new RefResult<IMongoDocument>();
        await mongoDBServiceProxy.Raw.Query(this.GetDatabaseConfigId(), typeof(T).Name, id, func, refResult);
        callback(id, refResult.Value);
    }

    public long GetMongoDBConfigId()
    {
        throw new NotImplementedException();
    }

    //private void OnLoadDBComponentFinish<T>(long id, IMongoDocument res)
    //    where T : EntityBase, IMongoDocument
    //{
    //    if (res != null)
    //    {
    //        var resBase = res as EntityBase;
    //        this.AddComponent(resBase!);
    //    }
    //    var type = typeof(T);
    //    var taskList = loadingComponent!.Get(type);
    //    loadingComponent!.Remove(type);
    //    taskList?.SafeSetResult(res);
    //}

    //public async ZFTask<T?> WaitLoadComponentTask<T>()
    //    where T : EntityBase, IMongoDocument
    //{
    //    var type = typeof(T);
    //    var task = ZFTask<IMongoDocument?>.CreateZFTask();
    //    if (!loadingComponent!.ContainsKey(type))
    //    {
    //        loadingComponent[type] = new();
    //    }
    //    loadingComponent[type].Add(task);
    //    var res = await task;
    //    return res as T;
    //}

    //private void EnsureInitComponentLoading()
    //{
    //    if (loadingComponent != null)
    //    {
    //        return;
    //    }
    //    loadingComponent = new();
    //}
}