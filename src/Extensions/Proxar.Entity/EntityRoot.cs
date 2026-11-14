using Proxar.Entity;
using Proxar.MongoDBExtension;
using Proxar.ServiceSynchronizationContext;

namespace Proxar.ServiceCore;


public class EntityRoot : TimerEntityBase
{
    private Dictionary<int, long> databaseStratrgyRootEntityDict = new Dictionary<int, long>();

    internal EntityRoot() : base()
    {
        this.InstanceId = EntityInstanceInt64IdGeneratorActorSingleton
            .Current
            .NewId();
        this.Id = this.InstanceId;
    }

    public static EntityRoot GetRoot()
    {
        return SynchronizationContextHelper
            .GetSynchronization<ActorSynchronizationContext>()!
            .GetServiceGlobalTimerObject()!;
    }

    public DatabaseStratrgyRootEntity GetDatabaseStratrgyRootEntity(ushort configId)
    {
        if (this.databaseStratrgyRootEntityDict.ContainsKey(configId))
        {
            var id = this.databaseStratrgyRootEntityDict[configId];
            return this.GetChild<DatabaseStratrgyRootEntity>(id)!;
        }
        var succ = DatabaseConfigManagerSingleton.Instance
            .ValidDatabaseConfig(configId);
        if (!succ)
        {
            throw new Exception($"database config not exist {configId}");
        }
        var obj = this.AddChild<DatabaseStratrgyRootEntity, ushort>(configId);
        obj.InitConfig(configId);
        databaseStratrgyRootEntityDict.Add(configId, obj.Id);
        return obj;
    }

}