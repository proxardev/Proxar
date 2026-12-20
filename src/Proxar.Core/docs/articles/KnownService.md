# 知名服务（KnownService）


知名服务是 Proxar 中的 特殊的一种服务，它在一个进程中，是唯一的，不存在第二个。

普通服务的 `ServiceId` 是动态生成的，未交换信息前，`节点 A` 无法直接找到 `节点 B` 上的某个特定服务。而对于知名服务，我们通过 节点 `WorkerId` + `服务类型`，即可在本地**直接算出**目标节点上，该服务的 `ServiceId` ，从而能实现跨节点Rpc。

### 1. 与普通服务的核心区别

| 特性 | 普通服务 | 知名服务 |
|---|---|---|
| **Id 生成方式** | 动态分配，无法提前预知 | 通过 `WorkerId` + `服务类型` **本地计算**得出 |
| **Id 获取方式** | 额外注册通知、额外的注册中心或查找机制 | 直接计算，**无需寻址** |
| **典型用途** | 玩家角色、动态业务对象 | 网关、中心服、全局单例 |

### 2. 如何定义知名服务

定义方式与普通服务类似，但需要额外继承 <xref:Proxar.ServiceCore.Interfaces.IKnownService> 接口，

```csharp
using Proxar.ServiceCore;
using Proxar.ServiceCore.Interfaces;

public partial class CenterService : ServiceBase, IKnownService
{
    [ServiceMethod]
    public void ReportData(string data)
    {
        // ...
    }
}
```

*  KnownServiceAttribute  
	继承 <xref:Proxar.ServiceCore.Interfaces.IKnownService> 后，框架内部会使用确定性哈希算法，计算出需要的序列号。但是极端情况下，计算的序列号可能冲突，导致编译报错。此时可以使用 <xref:Proxar.ServiceCore.KnownServiceAttribute> 指定序列号，确保绝对不冲突。可用序列号，参阅 [常量约定](ServiceConst.md)

	示例如下：

	```csharp
	using Proxar.ServiceCore;
	using Proxar.ServiceCore.Interfaces;

	public partial class CenterService : ServiceBase, IKnownService
	{
		[ServiceMethod]
		public void ReportData(string data)
		{
			// ...
		}
	}
	```



### 3. 如何创建与使用

*  **在目标节点创建**  
启动框架时，使用 <xref:Proxar.ServiceCore.Service.CreateUniqueService``1> 创建所需类型的知名服务。

	```csharp
	using Proxar.ServiceCore;
	var serviceId = Service.CreateUniqueService<CenterService>();
	```

* **在任意节点呼叫**  

	知道目标 `WorkerId` 后，使用 <xref:Proxar.ServiceCore.Service.ResolveUniqueServiceId``1(System.Int64)> 直接算出 Id，获取代理并调用。 假设目标节点 `WorkerId` 为 1 ，示例如下：

	```csharp
	var workerId = 1;
	var centerServiceId = Service.ResolveUniqueServiceId<CenterService>(workerId);
	var centerServiceProxy = Service.GetServiceProxy<CenterServiceProxy>(centerServiceId);
	centerServiceProxy.ReportData("Hello");
	```

### 4. 适用场景与避坑指南

**适用场景：**
- **网关服、中心服、全局单例**：每个节点上通常只有一个实例，且其他节点需要频繁访问它。
- **反向推送**：网关需要向玩家所在的逻辑服推送消息时，只需知道逻辑服的 `WorkerId`，即可通过知名服务机制定位。

**注意事项：**
- **唯一性**：在同一个节点（`WorkerId`）内，同一个知名服务类型只能有一个实例。
- **枚举/常量需一致**：所有节点必须使用相同的知名服务类型定义，否则算出的 `ServiceId` 会错位。
- **仅适用于“可知”服务**：它适合网关、中心服这类拓扑固定的服务。如果是动态创建的玩家对象，仍然需要通过其他方式（如交换注册）获取其 `ServiceId`。