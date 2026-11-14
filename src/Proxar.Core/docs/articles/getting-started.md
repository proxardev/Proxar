
## 基础准备工作

**创建一个新的 .NET 控制台项目，并安装 NuGet 包。**

```bash
dotnet add package Proxar.Core
```

## 完整示例

以下是定义服务、创建实例、并通过代理调用它的完整流程：

```csharp

using Proxar.AppHost;
using Proxar.ServiceCore;
using Proxar.Tasks;

namespace MyGame.Demo;

// 1. 定义服务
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