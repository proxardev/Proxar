using Proxar.ActorSingletonCore;
using Proxar.ServiceCore;
using Proxar.ServiceSynchronizationContext;
using Tea.Utils;

namespace Proxar.Entity;

public class EntityManagerActorSingleton :
    ActorSingleton<EntityManagerActorSingleton>
{
    private Dictionary<long, EntityBase> entityDict = new();
    private Dictionary<long, string> dcc = new();

    public static EntityRoot GetRoot()
    {
        return SynchronizationContextHelper
            .GetSynchronization<ActorSynchronizationContext>()!
            .GetServiceGlobalTimerObject()!;
    }

    internal void RegisterEntity(EntityBase entity)
    {
        if (entityDict.ContainsKey(entity.InstanceId))
        {
        }
        entityDict[entity.InstanceId] = entity;
    }

    internal void UnregisterEntity(long instanceId)
    {
        entityDict.Remove(instanceId);
    }

    public EntityBase? GetEntity(long instanceId)
    {
        return entityDict!.Get(instanceId);
    }

    public T? GetEntity<T>(long instanceId)
        where T : class
    {
        return entityDict!.Get(instanceId) as T;
    }

}