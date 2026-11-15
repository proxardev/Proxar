# 服务消息（Service Message）

## 1. 概述

在 Proxar 中，**服务消息**是 Actor 之间通信的唯一载体。每个服务（<xref:Proxar.ServiceCore.ServiceBase>）拥有独立的消息队列和 <xref:Proxar.ServiceSynchronizationContext.ActorSynchronizationContext> 执行上下文，业务逻辑天然单线程。所有进入 Actor 队列的内容，都必须是一个服务消息。


**从本质上讲，Actor 模型是“消息驱动”的（Message-Driven）。Actor 本身是被动的，它不拥有专属线程，不能主动发起行动。Actor 能做的一切事情——处理请求、执行定时任务、恢复异步状态——其唯一前提都是“收到了一条消息”。没有消息，Actor 就是静止的；有了消息，Actor 才会被唤醒并采取行动。**

回到 Proxar 中，**RPC 调用只是服务消息的一种表现形式**。常规 RPC 请求、定时器触发、上下文回调，都统一属于服务消息范畴——它们共同遵守同一套调度与执行模型。

---

## 2. IServiceMessage

<xref:Proxar.ServiceCore.Interfaces.IServiceMessage> 是 Proxar 服务消息体系的**根接口**。它的职责很简单：**标识一个对象可以被服务接收**——只要实现了它，就能被投递到服务的消息队列，最终被调度执行。

具体契约成员请直接点击 <xref:Proxar.ServiceCore.Interfaces.IServiceMessage> 查看。

---

## 3. 服务消息的主要类型

### 3.1 常规 RPC 消息

参阅 [Rpc](Rpc.md)

### 3.2 上下文回调消息

这也是 Proxar 消息模型比较重要的一层：**定时器回调、异步续体恢复，最终都是被包装成 `ContextActionMessage` 投递入队的**。

* 以定时器为例：

	- 定时器到期处理逻辑，向绑定上下文投递自身  
		```csharp
		// 时间轮到点，不直接执行回调，而是把"回这个服务的队列里跑"投递出去
		// TimerTaskObjectBase.Run：
		public void Run(long id)
		{
			var synchronizationContext = this.GetSynchronization();
			if (synchronizationContext == null)
			{
				return;
			}
			synchronizationContext.Post(this);
		}
	
		```
	- 上下文处理Post，获取绑定的服务，并租借一个ContextActionMessage消息，初始化后，将消息推入服务的消息队列。  

		```csharp
		internal override void Post(ISyncContextSchedule syncContextSchedule)
		{
			var service = this.attachedService;
			if (service == null)
			{
				return;
			}
			var msg = ContextActionMessage.Rent().Set(syncContextSchedule);
			msg.Init();
			service.PushMessage(msg);
		}
		```

`ContextActionMessage` 内部装的就是"待执行的东西"，有三个装法：`SendOrPostCallback + state`、裸 `Action`、`ISyncContextSchedule`（定时器任务实现的正是后者）。消费到时依次调用，回调就在服务的单线程上下文里跑起来了。


**特征**：定时器、异步续体等一切"需要在 Actor 上下文里执行的回调"的底层包装；由时间/事件驱动而非代理调用驱动。

### 3.3 自定义服务消息  

框架使用者可以自定义服务消息用于内部事件通知、批处理触发等场景，投递后会被调度器同等对待。但是一般来说，是无需自定义的，只用协议方法访问，本身就已经足够支持绝大部分场景，包括内部事件、批处理等，也可以自动享受框架内部针对这些消息的各种优化。


---


## 4. 与代理体系的关系

Proxar 的代理分为内部代理（<xref:Proxar.ServiceCore.Interfaces.IServiceProxy>）和外部代理（<xref:Proxar.ServiceCore.Interfaces.IExternalProxy>），两者物理隔离，客户端无法触达内部方法。但是无论消息来自内部代理、定时器还是网络收包，进入队列后都不再区分来源，统一按服务消息调度。

这种设计把**消息的产生**与**消息的调度执行**解耦：框架可以在不动 Actor 核心的前提下增加新的消息来源——定时器就是一个现成的例子。

---


## 5. 小结

理解 <xref:Proxar.ServiceCore.Interfaces.IServiceMessage> 作为统一抽象的地位，比记忆"哪些调用算消息"更根本：凡实现该接口并被投递到 Actor 队列的对象就是服务消息。RPC、定时器、网络收包只是这一抽象的不同来源。 

或者更基本的理解，Actor 模型是“消息驱动”的（Message-Driven），需要服务做出反应，需要给其投递消息（IServiceMessage）；服务在被调度执行中，必然是在处理消息中。