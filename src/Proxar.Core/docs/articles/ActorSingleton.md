# 服务级单例

<xref:Proxar.ActorSingletonCore.ActorSingleton`1> 提供 **服务粒度的单例能力**。

* 同一个服务内，每个派生类型最多只会存在一个实例；
* 不同服务之间互不共享。

## 与 Singleton<T> 的区别

| 维度 | Singleton<T> | <xref:Proxar.ActorSingletonCore.ActorSingleton`1> |
|---|---|---|
| 作用范围 | 进程内全局唯一 | 单个服务内唯一 |
| 实例数量 | 整个进程一份 | 每个服务一份 |
| 同步要求 | 跨线程访问需自行加锁 | 服务内串行处理，通常无需加锁 |
| 适用场景 | 全局配置、全局缓存、全局工具 |服务级定时器、服务级资源池、服务级状态 |


## 访问
在服务消息处理的生命周期内，直接通过 <xref:Proxar.ActorSingletonCore.ActorSingleton`1>.<xref:Proxar.ActorSingletonCore.ActorSingleton`1.Current> 属性即可返回当前服务内该类型的单例实例。

### 访问限制
<xref:Proxar.ActorSingletonCore.ActorSingleton`1>.<xref:Proxar.ActorSingletonCore.ActorSingleton`1.Current> 是服务上下文相关的。
* **允许访问**：仅允许在当前服务实例的消息处理中访问。
* **禁止访问**：切勿在非框架管理的线程（例如 Task.Run）中调用，否则将无法定位到正确的服务实例，并导致运行时错误。

## 典型使用场景

- **服务级状态管理**  
  例如每个服务维护一份独立的计数器、路由表、连接状态或业务缓存。

- **服务级资源管理**  
  例如每个服务持有一个对象池、文件句柄池、连接池或批处理缓冲区。

- **服务级协调器**  
  例如每个服务内只需要一个调度器、重试管理器、限流器或任务编排器。

- **服务级基础设施**  
  框架内部已经用它来承载服务内全局定时器 <xref:Proxar.Timer.TimerActorSingleton> ，实现定时器的生命周期与服务绑定。

## 服务级单例特性

- **服务内唯一**：同一个服务中，<xref:Proxar.ActorSingletonCore.ActorSingleton`1>.<xref:Proxar.ActorSingletonCore.ActorSingleton`1.Current> 始终返回同一个实例。
- **跨服务隔离**：不同服务拥有各自独立的单例实例。
- **懒创建**：首次访问时创建，未使用时不会产生实例。
- **可选初始化**：实现 <xref:Proxar.Core.ISingletonInitializer> 后，可在创建时执行初始化逻辑。
- **生命周期受管**：单例实例会随服务绑定，并在服务关闭时统一释放。

## 使用示例

```csharp
public sealed class ConnectionPoolActorSingleton : ActorSingleton<ConnectionPoolActorSingleton>, ISingletonInitializer
{
    private readonly Queue<MyConnection> _pool = new();

    public void Initialize()
    {
        for (int i = 0; i < 10; i++)
            _pool.Enqueue(new MyConnection());
    }

    public MyConnection Rent() => _pool.Dequeue();

    public void Return(MyConnection conn) => _pool.Enqueue(conn);

    public override void Dispose()
    {
        while (_pool.TryDequeue(out var conn))
            conn.Dispose();
    }
}
```

在服务消息处理中，可以通过 `ConnectionPoolActorSingleton.Current` 获取当前服务内的唯一实例。

```csharp
// 在服务消息处理中获取并使用
void OnMessage(MyRequest req)
{
    var conn = ConnectionPoolActorSingleton.Current.Rent();
    try { /* 使用 conn */ }
    finally { ConnectionPoolActorSingleton.Current.Return(conn); }
}
```

## 使用建议
* 适合放服务内共享、生命周期跟随服务的对象。
* 不适合放需要跨服务共享的全局状态，这类需求应优先考虑显式消息通信，例如，在一个服务中存储状态，其余服务通过协议方法访问该服务来设置。
* 避免直接修改全局数据。每个服务单线程执行，但所有服务共享同一份静态变量——直接写入会打破隔离，产生并发冲突。建议全局数据只读，确需修改时自行加锁，或改用服务间消息通信。
* 如果单例对象持有定时器、连接、流、句柄等资源，建议在 `Dispose` 中完成清理。