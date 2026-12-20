# 服务（Service）

服务是 Proxar 中的 Actor 单元：每个服务拥有独立的消息队列与同步上下文，其上的所有协议方法都在该服务的消息循环中**串行执行**，业务逻辑无需加锁。本文覆盖服务的定义、普通创建、唯一服务创建、代理获取、服务关闭。

## 定义服务
---

1. 定义服务类：定义一个分部类，继承自 <xref:Proxar.ServiceCore.ServiceBase>。必须是分部类（`partial`），源生成器会为协议方法生成分发代码与代理。
2. 定义协议方法：在类中编写方法并贴上 <xref:Proxar.ServiceCore.ServiceMethodAttribute> 标签，该方法即被识别为协议方法。
	* 若协议方法具备返回值，则生成的代理方法将是 `Call-Response` 模式的，可被等待，返回值类型应为 <xref:Proxar.Tasks.ZFTask`1>。
	* 若协议方法无返回值，则生成的代理方法将是单向发送的，请求方无需关心返回值。

```csharp
using Proxar.AppHost;
using Proxar.ServiceCore;
using Proxar.Tasks;

namespace MyGame.Demo;

internal partial class HelloService : ServiceBase
{
    [ServiceMethod]
    public async ZFTask<string> Greet(string name)
    {
        await ZFTask.CompletedTask;
        return $"Hello, {name}!";
    }

    [ServiceMethod]
    public void ReportOnline(long playerId)
    {
        Console.WriteLine($"Player {playerId} is online.");
    }
}
```

<xref:Proxar.ServiceCore.ServiceMethodAttribute> 支持两种写法：

* 无参构造：协议号（Proto）由源生成器自动生成，日常使用推荐这种。
* 指定协议号 `ServiceMethodAttribute(proto)`：协议号需要在当前服务内唯一，一般用于在自动生成协议号发生冲突时（冲突会有编译失败提示）。



### 协议方法变体

搭配<xref:Proxar.ServiceCore.ServiceMethodActionAttribute> 使用，控制源生成器为该协议方法额外生成的代理变体：

* `RawArgsMethod`：生成原始参数（RawArgs）版本的代理方法。该版本不执行序列化，直接传递消息负载，适合零拷贝的高频内部调用。
* `Queue0ArgsMethod`：生成把调用投递到 0 号优先队列的代理方法。服务消费消息时优先处理 0 号队列，适合需要插队的控制类消息。

```csharp
[ServiceMethod]
[ServiceMethodAction(rawArgsMethod: true, queue0ArgsMethod: true)]
public void UrgentStop(int reason)
{
    // ...
}

// 调用侧走优先队列 + 零拷贝变体
proxy.Queue0Raw.UrgentStop(1);
```

### 引用传递

默认情况下，`Call-Response` 的返回值走值语义（跨服务传递的是拷贝）。若确需在同进程服务之间传递引用对象，可使用 <xref:Proxar.ServiceCore.RefResult`1> 包装，需确保：

1. 调用返回前，调用方不使用该对象；
2. 调用返回后，被调用方不再使用或修改该对象。


## 创建服务
---

使用 <xref:Proxar.ServiceCore.Service.CreateService``1> 方法，可在当前进程创建 T 类型的服务，并返回目标服务的服务 Id。服务 Id 由雪花算法生成，集群内唯一。

```csharp
var helloServiceId = Service.CreateService<HelloService>();
```

约束与说明：

* T 必须继承 <xref:Proxar.ServiceCore.ServiceBase> 且具有**公共无参数构造函数**（`new()` 约束）。
* 创建成功后，框架会向新服务投递一条启动消息，服务随即进入 `Running` 状态并开始消费自己的消息队列。
* 同一服务类型可以创建任意多个实例，每个实例是独立的 `Actor` ，互不干扰。

## 创建唯一服务
---

同一服务组（进程）内**同类型只应存在一个**的服务，称为唯一服务，使用 <xref:Proxar.ServiceCore.Service.CreateUniqueService``1> 创建：

```csharp
var uniqueId = Service.CreateUniqueService<HelloService>();
```

与普通服务的差异：

* T 除继承 <xref:Proxar.ServiceCore.ServiceBase> 外，还必须实现 <xref:Proxar.ServiceCore.Interfaces.IKnownService>（知名服务标记接口），并贴 <xref:Proxar.ServiceCore.KnownServiceAttribute>。
* **幂等**：若该类型服务已创建，直接返回既有服务 Id，不会重复创建。

配套的两个查询方法：

* <xref:Proxar.ServiceCore.Service.GetUniqueService``1>：查询本进程内该唯一服务是否已创建，返回其 Id；未创建返回 `0`。只查不建。
* <xref:Proxar.ServiceCore.Service.ResolveUniqueServiceId``1(System.Int64)>：根据类型与目标工作节点（workerId）**推导**唯一服务的 Id，不依赖服务是否已经创建。可用于跨节点寻址场景。

```csharp
// 跨节点：直接算出 3 号节点上 ChatService 的服务 Id，无需关心它是否已启动
var chatId = Service.ResolveUniqueServiceId<ChatService>(3);
```

## 创建服务代理
---

代理均为源生成器自动生成，分为结构体与类两种，一般来说创建结构体代理即可，也能减少 GC。代理均为自动生成。

* 代理结构体，其名称为`服务名`+`Proxy`。
* 代理类，其名称则为`服务名`+`ProxyClass`。

创建代理结构体或代理类，都可使用 <xref:Proxar.ServiceCore.Service.GetServiceProxy``1(System.Int64)> 泛型方法。

* 创建代理结构体

	```csharp
	var helloServiceProxy = Service.GetServiceProxy<HelloServiceProxy>(helloServiceId);
	```

* 创建代理类

	```csharp
	var helloServiceProxyClass = Service.GetServiceProxy<HelloServiceProxyClass>(helloServiceId);
	```

在这之后，可以通过调用该结构体或代理类的方法，实现服务的协议方法的调用。

## RPC 调用
参阅 [Rpc](Rpc.md)

## 服务关闭

两种方式：
* 关闭、不等待关闭完成。  
使用 <xref:Proxar.ServiceCore.Service.CloseService(System.Collections.Generic.List{System.Int64})>，传入服务 Id 列表：

	```csharp
	Service.CloseService(new List<long> { serviceId });
	```
* 关闭、等待关闭完成  
获取服务基类的代理，调用 `ExecuteServiceClose`
	```csharp
	var proxy = Service.GetServiceProxy<ServiceBaseProxy>(serviceId);
	await proxy.ExecuteServiceClose();
	```

关闭是**优雅关闭**，流程为：服务进入 <xref:Proxar.ServiceCore.ServiceStatus.WaitClose> 状态 → 触发可重写的 <xref:Proxar.ServiceCore.ServiceBase.OnCloseService> 钩子（异步）→ 等待队列中已有消息全部执行完毕 → 清空残余消息 → 进入 <xref:Proxar.ServiceCore.ServiceStatus.Close> 状态并从服务表移除。要点：

* <xref:Proxar.ServiceCore.ServiceBase.OnCloseService> 是资源回收的标准出口，派生类重写它做落盘、注销等操作；它在该服务的消息循环中执行，可安全访问服务自身状态。
* <xref:Proxar.ServiceCore.ServiceStatus.WaitClose> 期间新消息仍会被接收但排在关闭流程之后，最终会被清空；`Call-Response` 的调用方会收到服务已关闭的错误。
* 关闭是异步过程，发起 `CloseService` 不等于服务已消失。

### 服务状态

服务状态由 <xref:Proxar.ServiceCore.ServiceStatus> 表达：`None`（未启动）、`Running`（运行中）、`WaitClose`（等待关闭）、`Close`（已关闭）。通过 <xref:Proxar.ServiceCore.ServiceBase.GetServiceStatus> 或 <xref:Proxar.ServiceCore.ServiceBase.IsServiceStatus(Proxar.ServiceCore.ServiceStatus)> 查询。

## 其他常用能力
---

* **下一帧执行**：<xref:Proxar.ServiceCore.Service.NextFrame(System.Action)> 把操作投递到当前服务消息队列，下一帧执行；无参重载 <xref:Proxar.ServiceCore.Service.NextFrame> 返回一个将在下一帧完成的 <xref:Proxar.Tasks.ZFTask>，可用于异步等待。典型用途：把当前消息处理的后续逻辑让出，避免长逻辑阻塞本帧。

	```csharp
	await Service.NextFrame();
	// 下一帧继续
	```

* **当前服务 Id**：在服务内部通过 <xref:Proxar.ServiceCore.ServiceBase.GetServiceId> 获取。


## 对外导出服务
---

默认协议方法只能被服务端内部（含客户端经网关转发的内部服务）调用。需要让客户端或外部系统直接调用的服务，用一对特性标注：

* 类上贴 <xref:Proxar.ServiceCore.ExternalProxyIdAttribute>，指定外部代理标识符 `ProxyId`（当前模块内唯一）。
* 具体方法上贴 <xref:Proxar.ServiceCore.ServiceMethodExportAttribute>，被标注的协议方法会被源生成器生成到外部代理（`服务名`+`ExternalProxy`）中。

此外，对项目增加代理模块前缀配置：`csproj` 中 增加 `ModuleExternalProxyPreId`
```
  <PropertyGroup>
	<ModuleExternalProxyPreId>1</ModuleExternalProxyPreId>
  </PropertyGroup>
```

外部代理配合 `ProxyId` 与模块前缀（csproj 中 `ModuleExternalProxyPreId`）组成最终路由 Id，由网关完成客户端到目标服务的转接。

外部代理的使用方式，与内部代理完全一致。

## 使用建议
---

* 按职责拆分服务：一个服务一段职责，服务数量多不是负担——每个服务只有消息队列内存开销，调度由统一的线程池承担。
* 有状态数据归属服务内部字段，服务之间只通过协议方法交互；不要在服务间共享可变对象（确需传引用用 <xref:Proxar.ServiceCore.RefResult`1> 并遵守其约定）。
* 不要在协议方法内做长时间同步阻塞（如`同步 IO`、`Thread.Sleep`），它会卡住该服务消息循环，异步操作使用 <xref:Proxar.Tasks.ZFTask`1> 或 <xref:Proxar.Tasks.ZFTask>。
