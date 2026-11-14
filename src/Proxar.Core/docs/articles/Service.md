## 定义服务
---
1. 定义服务类：定义一个分部类，继承自@Proxar.ServiceCore.ServiceBase.
2. 定义协议方法：在定义好的类中，编写方法，贴上@Proxar.ServiceCore.ServiceMethodAttribute 标签，该方法即可被识别成协议方法。
	* 若协议方法具备返回值，则该协议方法将是Call-Response模式的，可被等待。
	* 若协议方法无返回值，该协议方法将是单向发送的，请求方无需关心返回值。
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
## 创建服务
---

使用@Proxar.ServiceCore.Service.CreateService``1 方法，可在当前进程创建T类型的服务，并返回目标服务的服务Id。
```csharp
var helloServiceId = Service.CreateService<HelloService>();
```

## 创建服务代理
---

代理分为两种，一种是结构体，一种是类。一般来说，创建结构体代理即可，也能减少GC。代理均为自动生成。

* 代理结构体，其名称为`服务名`+`Proxy`。
* 代理类，其名称则为`服务名`+`ProxyClass`。

创建代理结构体或代理类，都可使用@Proxar.ServiceCore.Service.GetServiceProxy``1(System.Int64) 泛型方法。

* 创建代理结构体
	```csharp
	var helloServiceProxy = Service.GetServiceProxy<HelloServiceProxy>(helloServiceId);
	```
* 创建代理类
	```csharp
	var helloServiceProxyClass = Service.GetServiceProxy<HelloServiceProxyClass>(helloServiceId);
	```

在这之后，可以通过调用该结构体或代理类的方法，实现服务的协议方法的调用。

## RPC调用
---

在获取到服务代理结构体或代理类后，可以实现Rpc调用，分以下两种模式。

* 请求-响应式调用

	对于协议方法具备返回值的，在调用代理对应的方法后，可使用await等待结果返回，示例如下。

	```csharp
	string result = await helloServiceProxy.Greet("Proxar");
	Console.WriteLine(result); // 输出: Hello, Proxar!
	```

* 单向发送

	对于没有返回值的协议方法，代理方法返回值是void，无需等待。示例如下。

	```csharp
	helloServiceProxy.ReportOnline(999);
	```