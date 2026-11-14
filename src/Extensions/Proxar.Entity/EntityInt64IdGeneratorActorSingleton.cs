using Proxar.Core;
using Proxar.IdGenerator;

namespace Proxar.Entity;

public sealed class EntityInt64IdGeneratorActorSingleton :
    IdGeneratorActorSingleton<EntityInt64IdGeneratorActorSingleton, long, Int64IdGenerator>,
    ISingletonInitializer
{
    public void Initialize()
    {
        this.NewId();
    }
}