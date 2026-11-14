
using MongoDB.Bson.Serialization.Attributes;
using Proxar.IdGenerator;
using Proxar.ServiceSynchronizationContext;
using Proxar.Tasks;
using Proxar.Timer;
using Proxar.Timer.Interfaces;

namespace Proxar.Entity;

public class TimerEntityBase : EntityBase, ITimerObject
{
    private const bool DELAY_REMOVE_TIMER = true;
    private const int PER_REMOVE_TIMER_COUNT = 12;

    [BsonIgnore]
    private TimerBase entityTimer = new(GetTimerIdGenerator(),
        DELAY_REMOVE_TIMER, PER_REMOVE_TIMER_COUNT);

    private static Int64IdGenerator GetTimerIdGenerator()
    {
        var synchronizationContext = SynchronizationContextHelper
            .GetSynchronization<ActorSynchronizationContext>()!;
        return synchronizationContext.GetTimerIdGenerator();
    }

    protected override void DisposeResource()
    {
        this.entityTimer.Dispose();
    }

    public void CancelAllTimer()
    {
        this.entityTimer.CancelAllTimer();
    }

    public void CancelTimer(long id)
    {
        this.entityTimer.CancelTimer(id);
    }

    public async ZFTask Delay(long milliSecond)
    {
        await this.entityTimer.Delay(milliSecond);
    }

    public void DisposeTimerResources()
    {
        this.entityTimer.DisposeTimerResources();
    }

    public long IntervalTimerCall(long milliSecond, Action action)
    {
        return this.entityTimer.IntervalTimerCall(milliSecond, action);
    }

    public long IntervalTimerCall<T>(long milliSecond, Action<T> action, T args)
    {
        return this.entityTimer.IntervalTimerCall(milliSecond, action, args);
    }

    public long TimerCall(long milliSecond, Action action)
    {
        return this.entityTimer.TimerCall(milliSecond, action);
    }

    public long TimerCall<T>(long milliSecond, Action<T> action, T args)
    {
        return this.entityTimer.TimerCall(milliSecond, action, args);
    }

    public bool HasTimer(long id)
    {
        return this.entityTimer.HasTimer(id);
    }

}