# Rpc

## 模式

* 请求-响应式调用

    对于具备返回值的协议方法，生成的代理方法，其返回值为 <xref:Proxar.Tasks.ZFTask`1> ，需使用 `await` 等待结果返回。

* 单向发送

    对于没有返回值的协议方法，生成的代理方法，其返回值为 `void`。这是一种“即发即忘（`Fire-and-Forget`）”的模式，方法执行后不可被 `await`。

## 异常

### 异常说明

* 请求-响应式调用
    - 若在调用发起阶段发生任何异常（如参数序列化失败），这些异常将立即抛出；
    - 发送成功后，若发生任何异常，这些异常将被封装在 <xref:Proxar.Tasks.ZFTask`1> 中，在 `await` 时抛出，从而中断当前的业务流程。

* 单向发送
    - 若在调用发起阶段发生任何异常（如参数序列化失败），这些异常将立即抛出；
    - 发送成功后，由于是单向发送，后续无论发生任何异常，都不会回传给调用方。

### 自动捕获 Rpc 异常

在一些不期望中断业务流程的场景，可使用 <xref:Proxar.ServiceCore.Rpc.ZFTaskExtensions.AsRpcResult``1(Proxar.Tasks.ZFTask{``0})> ，捕获异常，阻止异常抛出。  
使用此方式，建议判断返回值 <xref:Proxar.ServiceCore.Rpc.RpcResult`1>的<xref:Proxar.ServiceCore.Rpc.RpcResult`1.Code>，确认是否调用成功。  
示例如下：

```csharp
var result = await proxy.Greet("Proxar").AsRpcResult();
if (result.Code != RpcCode.Success)
{
    // 执行错误处理。
}
else
{
    var value = result.Value;
}
```

* **注意**：<xref:Proxar.ServiceCore.Rpc.ZFTaskExtensions.AsRpcResult``1(Proxar.Tasks.ZFTask{``0})> 并非万能，它只能捕获封装在 <xref:Proxar.Tasks.ZFTask`1>  中的后续异常，**不可捕获在调用发起阶段（如发送过程、序列化失败）立即抛出的同步异常**。发起阶段的异常，仍需使用 `try-catch` 包裹调用代码来捕获。

### Rpc 超时

`Rpc` 超时也是异常的一种，当发生 `Rpc` 超时，底层将会抛出 <xref:Proxar.ServiceCore.CustomException.ServiceRpcTimeoutException> 异常。请求-响应式的超时异常可被 <xref:Proxar.ServiceCore.Rpc.ZFTaskExtensions.AsRpcResult``1(Proxar.Tasks.ZFTask{``0})> 捕获处理。

## Rpc 参数设定

### 设定 Rpc 超时时间

有两种设定方式：

* 全局设置

    在启动进程的时候，使用 <xref:Proxar.AppHost.AppHostBuilder.ConfigureRpcConfig*> 配置函数进行配置。示例如下：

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

    在发起 `Rpc` 调用前，创建 <xref:Proxar.ServiceCore.Rpc.RpcArgs> 结构体，设置超时时间。在 `Rpc` 调用发起后，对 <xref:Proxar.ServiceCore.Rpc.RpcArgs> 结构体调用 `Dispose`，以还原配置，避免影响此后的默认调用。
    示例如下：

    ```csharp
    ZFTask<string> task = null;
    int seconds = 40;
    using (var rpcArgs = new RpcArgs())
    {
        rpcArgs.SetTimeout(seconds);
        task = helloServiceProxy.Greet("Proxar");
    }
    string result = await task;
    ```

    推荐使用 using，使得在发起调用后，会自动还原配置。

### 设置本地 Rpc 是否抛超时异常

这里本地 `Rpc` 指的是 `Actor` 向当前进程的另一个 `Actor` 发起的 `Call-Response` 调用。

有些业务逻辑或需求认为本地调用必然不可能超时，只是返回快慢的区别，因此提供开关。当开关被设置为 `false` 时，本地 `Call-Response` 调用将不会抛出超时异常。

该设置只能通过全局设置完成，在进程启动时，可使用 <xref:Proxar.AppHost.AppHostBuilder.ConfigureRpcConfig*> 配置，示例如下：

```csharp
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