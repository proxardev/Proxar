# 定时器

Proxar 为服务提供内置的定时器能力。定时器回调始终被调度回**注册时所在服务**的消息循环中执行，遵守 Actor 模型的串行执行约定，回调内访问服务内状态无需加锁。

有两种使用方式：

- **服务级公共定时器**：直接使用 <xref:Proxar.Timer.TimerActorSingleton>，无需任何声明，开箱即用，生命周期跟随服务。
- **对象级定时器**：继承 <xref:Proxar.Timer.TimerBase> 获得定时器能力，定时器生命周期跟随该对象；**该对象销毁（`Dispose`）时，其注册的定时器自动取消**。

## 服务级公共定时器

每个服务内置一个公共定时器实例，在服务消息处理中通过 <xref:Proxar.ActorSingletonCore.ActorSingleton`1.Current> 直接获取：

```csharp
ITimerObject timer = TimerActorSingleton.Current;

// 500 毫秒后执行一次
long id = timer.TimerCall(500, () => Console.WriteLine("tick"));

// 每 1000 毫秒重复执行
long intervalId = timer.IntervalTimerCall(1000, () => Console.WriteLine("beat"));

// 取消
timer.CancelTimer(intervalId);
```

与[服务级单例](ActorSingleton.md)中的约定一致，<xref:Proxar.Timer.TimerActorSingleton>.<xref:Proxar.ActorSingletonCore.ActorSingleton`1.Current> 也是服务上下文相关的，只能在当前服务的消息处理中访问。

## 对象级定时器


派生类继承 <xref:Proxar.Timer.TimerBase> 即获得完整的定时器 API，并实现 <xref:Proxar.Timer.Interfaces.ITimerObject>：

```csharp
public sealed class SessionTimer : TimerBase
{
    public void StartHeartbeat()
    {
        // 每 5 秒发一次心跳
        this.IntervalTimerCall(5000, SendHeartbeat);
    }

    private void SendHeartbeat()
    {
        // ...
    }
}
```

- **必须在服务的消息处理中构造**。<xref:Proxar.Timer.TimerBase> 在构造时捕获当前服务的上下文（用于生成定时器 Id，以及把回调调度回该服务）。在服务上下文之外 `new` 会直接抛出 `NullReferenceException` 或 <xref:Proxar.ServiceCore.CustomException.BindSynchronizationContextFailException>。
- **对象销毁，定时器自动跟着销毁**。`TimerBase.Dispose` 会取消该对象注册的全部定时器，无需逐个记录并手动取消。
- **销毁责任在使用方**。框架不会替你销毁自建对象（详见下方[生命周期](#生命周期)），请确保它最终被 `Dispose`。




## API 一览

参考 <xref:Proxar.Timer.Interfaces.ITimerObject>


## 生命周期

| 定时器载体 | 定时器何时清理 |
|---|---|
| <xref:Proxar.Timer.TimerActorSingleton>（服务级公共定时器） | **手动取消**或**服务销毁时自动全部取消**|
| <xref:Proxar.Timer.TimerBase> 派生类 | **手动取消**或**仅在该对象自身 `Dispose` 时取消**。服务销毁不会自动清理此类对象的定时器 |


即使忘记清理，也不会出现错误回调，框架有两重兜底：

- 定时器触发前会校验载体对象与所属服务的状态，发现服务或对象已销毁则直接丢弃该次回调，不会回调到无效对象上；
- 服务关闭后，向其消息队列投递的调度请求会被直接丢弃。

代价是资源层面的：未取消的延迟定时器会继续滞留在时间轮上，直到原定触发时刻才被回收。因此请养成"用完即 `Dispose`"的习惯，不要依赖兜底。

## 实现与精度说明

- 底层由进程内共享的时间轮（HashedWheelTimer，tick 粒度 20 毫秒）驱动，注册与取消的开销很低，适合大量短周期定时器（如心跳、冷却、超时检测）。
- 由于 tick 粒度为 20 毫秒，实际触发时间在设定值之后的 20 毫秒内，属于业务定时器精度，不适合高精度计时场景。
- 回调统一经所属服务的同步上下文调度，即：定时器到期后，回调作为该服务的一条"消息"排队执行。若服务正忙于处理耗时消息，回调会相应延后，不会打断串行执行。

## 使用建议

- 服务级的周期性任务（心跳、定时存档、超时巡检）直接用 <xref:Proxar.Timer.TimerActorSingleton>.<xref:Proxar.ActorSingletonCore.ActorSingleton`1.Current>，省去自己管理生命周期。
- 生命周期明显短于服务的逻辑单元（会话、技能冷却、请求超时），用继承 <xref:Proxar.Timer.TimerBase> 的对象承载，销毁即自动清理。
- 定时器 Id 仅在注册它的对象内有效。
