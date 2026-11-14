## Rpc分以下两种模式。
---

* 请求-响应式调用

	对于协议方法具备返回值的，在调用代理结构体相应的方法后，可使用await等待结果返回。


* 单向发送

	对于没有返回值的协议方法，代理方法返回值是void，方法被执行后，不可被await。对于这种，若执行过程中发生异常，不会中断本调用栈。

## 异常
---
* 对于单向发送的Rpc，若内部有异常，不会被抛出到堆栈上。
* 若是请求-响应式调用，若有异常，异常被存储在@Proxar.Task.ZFTask``1 中。

### 自动捕获Rpc异常
在一些不期望中断业务流程的场景，可使用AsRpcResult，捕获异常，阻止异常抛出。

使用此方式，建议判断RpcResult的Code字段，判断是否调用成功。

### Rpc超时
Rpc超时其实也是异常的一种，当发生Rpc超时，底层将会抛出ServiceRpcTimeoutException异常。

## Rpc参数设定
---

### 设定Rpc超时时间
有两种设定方式：
* 全局设置

	在启动进程的时候，使用AppHostBuilder.ConfigureRpcConfig配置函数进行配置。示例如下
	```csharp
	var host = AppHostBuilder.Instance;
	host.ConfigureRpcConfig(
			builder =>
			{
				builder.ConfigureGlobalRpcTimeoutSeconds(60);
			}
		)
		.Build();
	```

* 单次设置

	在发起Rpc调用前，创建RpcArgs结构体，设置超时时间。在Rpc调用发起后，对RpcArgs结构体调用Dispose，以还原配置，避免影响此后的默认调用。
	示例如下

	```csharp
	ZFTask<string> task = null;
	int seconds = 40;
	using (var rpcArgs = new RpcArgs())
	{
		rpcArgs.SetTimeout(seconds);
		task = helloServiceProxy.Greet("Proxar");
	}
	string result = task;
	```

	推荐使用using，使得在发起调用后，会自动还原配置。

### 设置本地Rpc是否抛超时异常
本地Rpc指的是Actor向当前进程的另一个Actor发起的`Call-Response`调用。

有些业务逻辑或需求需认为本地调用必然不可能超时，只是返回快慢的区别，因此提供开关。当被设置为`false`时，本地`Call-Response`调用将不会抛出超时异常。

该设置只能通过全局设置完成，在进程启动时，可使用AppHostBuilder.ConfigureRpcConfig配置，示例如下：

```CSharp
var isLocalRpcCheckTimeout = true;
var host = AppHostBuilder.Instance;
host.ConfigureRpcConfig(
		builder =>
		{
			builder.ConfigureLocalRpcCheckTimeout(isLocalRpcCheckTimeout);
		}
	)
	.Build();
```