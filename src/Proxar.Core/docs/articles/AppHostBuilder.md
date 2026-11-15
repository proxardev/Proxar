# Proxar 启动配置教程：AppHostBuilder

<xref:Proxar.AppHost.AppHostBuilder> 是 Proxar 应用的启动入口与配置中枢。它的核心定位是**服务各项配置的构建者**：在应用启动之前，由它完成参数解析、服务分组编排、基础设施替换等准备工作，最终通过 `Build()` 将一切锁定，进入稳定的消息驱动运行态。

## 1. 基本启动骨架

所有 Proxar 应用都遵循同一个链式调用范式。：

```csharp
using Proxar.AppHost;

public static void Main(string[] args)
{
    AppHostBuilder.Instance
        .SetCommandLineArgs(args)          // ① 接入命令行参数
        .ConfigureDefaultServiceGroup(...) // ② 编排服务与启动逻辑
        .Build();                          // ③ 构建并启动
}
```


## 2. 构建流程与执行顺序

`Build()` 是链式调用的终点，源码内部有 `alreadyBuild` 开关，**重复调用会被静默忽略**。它的执行顺序如下：

1. **加载配置**：用命令行找 `--ConfigFile` 指定的 JSON，绑定成 <xref:Proxar.AppHost.AppOptions>（或你扩展的自定义类）。
2. **创建默认服务组**：默认 Flag 为 `"Server"`。
3. **应用服务组配置**：将你在 `ConfigureDefaultServiceGroup` 里注册的回调依次挂载。
4. **启动默认服务组**：初始化全局设施（日志目录、异常处理等），创建网关等唯一服务，并执行你注册的启动回调。
5. **创建其余服务组**：由 `CreateServiceGroup` 注册的组依次启动。
6. **进入运行态**：调用 `ServiceManager.Freeze()` 锁定注册体系。
7. **主线程动作**：默认执行空转循环（`Thread.Sleep(1)`）把主线程挂住，防止进程退出。



## 3. 基础配置与参数注入

### 3.1 接入命令行与配置类：`SetCommandLineArgs` + `ConfigureAppOptions<T>`

启动配置走标准的 Microsoft.Extensions.Configuration 绑定：命令行传入 `--ConfigFile=xx.json` 加载文件，且**命令行参数优先级最高**，会覆盖 JSON 同名项。

默认配置类 <xref:Proxar.AppHost.AppOptions> 包含核心启动参数：
- `WorkerId`：工作节点 Id（编入雪花 Id，决定跨节点路由）。
- `Ip` / `Port`：集群内部通讯监听地址。
- `ClientIp` / `ClientPort`：对外客户端（玩家）连接入口。
- `ClusterConfigFile`：集群配置文件名。

如果需要扩展自己的启动配置（如数据库连接串、业务开关），继承并注册即可：

```csharp
public class MyOptions : AppOptions
{
    public string DbConn { get; init; } = string.Empty;
}

// 启动时注入：
.ConfigureAppOptions<MyOptions>()
```

### 3.2 注册业务启动入口：`ConfigureDefaultServiceGroup`

这是启动配置的主要舞台。通过 `AddServiceGroupStartAction` 注册的回调（支持异步 `ZFTask`）：

```csharp
.ConfigureDefaultServiceGroup(group =>
{
    group.AddServiceGroupStartAction(async serviceId =>
    {
        // 在这里创建服务、发起初始化调用等等
        var svc = Service.CreateUniqueService<LoginService>();
    });
})
```
*提示：可以注册多个回调，按顺序执行。*

---

## 4. 运行时与基础设施配置

### 4.1 运行时参数：`ConfigureService`
调配服务线程池与 ID 生成策略：

```csharp
.ConfigureService(x => x
    .UseThreadCount(16)                      // 服务线程池线程数，默认 10
    .UseServiceSnowflakeIdBaseYear(2025))    // 雪花 Id 基准年，默认 2026
```

### 4.2 替换网络层实现：`ConfigureChannel`
接入服务发现或自定义通信协议：

```csharp
.ConfigureChannel(x => x
    .UseEndpointResolver(new EtcdEndpointResolver()) // 替换默认的集群配置解析
    .UseChannelFactory(new MyChannelFactory()))      // 替换跨节点通道创建
```

### 4.3 日志与异常：`ConfigureLogger`
配置全局日志与捕获异常或错误出口。**正式项目强烈建议配置 `SetErrorAction`**，方便将漏出的异常或错误统一上报监控系统：

```csharp
.ConfigureLogger(cfg => cfg
    .SetLoggerFactory(new NLogLoggerFactory())
    .SetErrorAction((exception, msg) => AlertHelper.Report(exception, msg)))
```

### 4.4 RPC 超时策略：`ConfigureRpcConfig`
针对有返回值等待的 RPC 消息：

```csharp
.ConfigureRpcConfig(cfg => cfg
    .ConfigureLocalRpcCheckTimeout(false)     // 关闭同进程 RPC 超时检查，省开销
    .ConfigureGlobalRpcTimeoutSeconds(30))    // 全局超时秒数，默认 60
```

### 4.5 单进程多集群：`CreateServiceGroup`
用于在同一个进程内开逻辑隔离的服务组（常用于测试环境同时起“服务端”和“客户端”）：

```csharp
.CreateServiceGroup(group =>
{
    group.Flag = "Client";  // 默认组是 Server
    group.WorkerId = 2;     // 分配该组的独立 WorkerId
})
```

### 4.6 接管主线程：`ConfigureMainThreadAction`
默认主线程是空转保活。测试场景下可以替换它，将主线程控制权交还给测试框架：

```csharp
.ConfigureMainThreadAction(() => { /* 这里的代码执行完，Build() 就返回，Main 走到结尾进程退出 */ })
```

---

## 5. 综合示例

```csharp
public static void Main(string[] args)
{
    AppHostBuilder.Instance
        .ConfigureAppOptions<MyOptions>()
        .SetCommandLineArgs(args)
        .ConfigureLogger(cfg => cfg.SetErrorAction((e, msg) => AlertHelper.Report(e, msg)))
        .ConfigureService(x => x.UseThreadCount(16))
        .ConfigureRpcConfig(x => x.ConfigureGlobalRpcTimeoutSeconds(30))
        .ConfigureChannel(x => x.UseEndpointResolver(new EtcdEndpointResolver()))
        .ConfigureDefaultServiceGroup(group =>
        {
            group.AddServiceGroupStartAction(async serviceId =>
            {
                Service.CreateUniqueService<LoginService>();
                var gate = Service.CreateUniqueService<GateListenerService>();
                await gate.StartListening();
            });
        })
        .Build();
}
```
启动命令示例：`dotnet MyGame.Server.dll --ConfigFile=Config.Json --WorkerId=1 --Port=9001`

---

## 6. 最佳实践与避坑指南

1. **WorkerId 全集群必须唯一**：它直接编进服务雪花 Id 用于跨节点路由，一旦冲突会导致路由错乱。多进程部署必须用 `--WorkerId=` 区分。
2. **`Build()` 只生效一次**：重复调用会被忽略。没有热更新机制，改配置必须重启。
3. **主线程接管风险**：如果自定义了 `ConfigureMainThreadAction`，该 action 一旦返回，`Build()` 也就返回了，随后进程退出。。
4. **优雅停机**：关闭服务请调用 `<xref:Proxar.ProxarHost.Exit>`，它会取消服务线程、停时间轮等收尾工作，**切勿直接强杀进程**。

---

## 7. 小结

| 启动时想做的事 | 对应方法 |
|---|---|
| 读配置、扩展自己的配置类 | `SetCommandLineArgs` + `ConfigureAppOptions<T>` |
| 声明业务启动入口（建服务、开监听） | `ConfigureDefaultServiceGroup` + `AddServiceGroupStartAction` |
| 调线程数、雪花 ID 基准年 | `ConfigureService` |
| 换服务发现或通道实现 | `ConfigureChannel` |
| 接日志库、挂异常上报 | `ConfigureLogger` |
| 调 RPC 超时策略 | `ConfigureRpcConfig` |
| 一进程模拟多集群（测试） | `CreateServiceGroup` |
| 接管主线程（仅特殊场景） | `ConfigureMainThreadAction` |