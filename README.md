# Proxar

Proxar 是一个轻量、高性能的 .NET Actor 服务框架。它使用编译时生成的强类型代理，统一了服务调用的方式，让远程通信像本地方法一样简单且类型安全。

[![Documentation](https://img.shields.io/badge/docs-proxardev.github.io/Proxar-blue)](https://proxardev.github.io/Proxar/)

## 核心设计目标

- **方法即协议，调用即通讯**  
定义服务协议方法即定义协议，调用代理方法即完成 RPC。代理及其协议方法自动生成，通常也无需手写 Message 类或 Message Handler，编译期保证调用类型安全。

- **统一交互**  
服务端-服务端、服务端-客户端等所有交互统一走服务代理，使用同一套调用模型。

- **高性能**  
编译时生成代理，零反射；MessagePack 流式序列化 + 池化 Buffer，减少中间拷贝与分配；支持多线程并行处理多个 Actor 消息。

---

## 核心特性

| 特性 | 说明 |
| :--- | :--- |
| **Actor 模型** | 每个服务拥有独立的消息队列和上下文，业务逻辑天然单线程，无需手动加锁 |
| **自定义异步 `ZFTask`** | 自定义异步类型替代标准 `Task`，默认支持池化，结果消费后自动归还对象池，配合自定义状态机实现近乎零 GC 压力；生命周期与服务绑定，销毁时自动清理未完成任务 |
| **MessagePack 序列化 + 池化 Buffer** | 消息基于 `IBufferWriter<byte>` 与 `MessagePackReader` 做流式读写，避免参数序列化时的中间拷贝与额外分配 |
| **编译期安全（Roslyn Analyzer）** | 独立分析器项目在编译阶段拦截协议方法等的定义问题，确保符合框架要求 |
| **自动代码生成（Source Generator）** | 编译期生成 `Actor` 的代理方法、消息分发方法等代码，消除手写模板 |
| **透明远程调用** | 使用服务 ID 以及代理结构体或对象，即可实现本地、远程的 RPC，像调用本地方法一样 |
| **内部 / 外部代理分离** | `IServiceProxy`（内部）与 `IExternalProxy`（外部）两套代理物理隔离，客户端无法触达内部方法 |
| **基础设施** | 哈希轮定时器（基于 HashedWheelTimer）、可等待 RPC （含异常或超时处理）、外部网关 `GateWay` |
| **热更新（扩展能力）** | 提供 `[Hotfix]` 标记与补丁机制（基于 Harmony），作为扩展特性提供，以支持必要的在线热更新 |

---

## 快速开始

### 基础准备工作

**创建一个新的 .NET 控制台项目，并安装 NuGet 包。**

```bash
dotnet add package Proxar.Core
```

### 完整示例

以下是定义服务、创建实例、并通过代理调用它的完整流程：

```csharp

using Proxar.AppHost;
using Proxar.ServiceCore;
using Proxar.Tasks;

namespace MyGame.Demo;

// 1. 定义服务
internal partial class HelloService : ServiceBase
{
    [ServiceMethod(1)]
    public async ZFTask<string> Greet(string name)
    {
        await ZFTask.CompletedTask;
        return $"Hello, {name}!";
    }

    [ServiceMethod(2)]
    public void ReportOnline(long playerId)
    {
        Console.WriteLine($"Player {playerId} is online.");
    }
}

// 2. 启动入口
internal class Program
{
    public static void Main(string[] args)
    {
        AppHostBuilder.Instance
            .SetCommandLineArgs(args)
            .ConfigureDefaultServiceGroup(hostCluster =>
            {
                hostCluster.AddServiceGroupStartAction(async serviceId =>
                {
                    var helloServiceId = Service.CreateService<HelloService>();
                    await CallHelloService(helloServiceId);
                });
            })
            .Build();
    }

    public static async ZFTask CallHelloService(long helloServiceId)
    {
        // 创建代理，传入目标服务的唯一 ID
        var proxy = Service.GetServiceProxy<HelloServiceProxy>(helloServiceId);

        // 单向消息：无需等待响应
        proxy.ReportOnline(999);

        // 可等待 RPC：调用远程方法并获取返回结果
        string result = await proxy.Greet("Proxar");
        Console.WriteLine(result); // 输出: Hello, Proxar!

    }
}

```


## 文档

完整文档、教程与 API 参考请访问 [Proxar 文档](https://proxardev.github.io/Proxar/)。

## 许可证

本项目基于 [Apache-2.0](LICENSE) 许可证开源。
