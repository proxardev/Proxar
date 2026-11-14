using Proxar.Core;
using Proxar.IdGenerator;

namespace Proxar.Entity;

public sealed class EntityInstanceInt64IdGeneratorActorSingleton :
    IdGeneratorActorSingleton<EntityInstanceInt64IdGeneratorActorSingleton, long, Int64IdGenerator>,
    ISingletonInitializer
{
    public void Initialize()
    {
        this.NewId();

    }
}