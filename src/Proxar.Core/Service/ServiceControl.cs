/*
 * Copyright 2026 Proxar
 * SPDX-License-Identifier: Apache-2.0
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 * 
 *     http://www.apache.org/licenses/LICENSE-2.0
 * 
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */


using MessagePack;
using Proxar.CustomAttribute;
using Proxar.ServiceCore.CustomException;
using Proxar.ServiceCore.Interfaces;
using Proxar.ServiceCore.Message;
using Proxar.ServiceCore.Rpc;
using Proxar.ServiceSynchronizationContext;
using Proxar.Tasks;
using Proxar.Utilities;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Proxar.ServiceCore;


/// <summary>
/// 提供创建服务、获取服务代理、发送消息等核心操作的服务静态工具类。
/// </summary>
public static partial class Service
{
    /// <summary>
    /// 创建指定类型的服务实例。
    /// </summary>
    /// <typeparam name="T">要创建的服务类型，必须继承自 <see cref="ServiceBase"/> 且具有无参数构造函数。</typeparam>
    /// <returns>新创建服务的唯一标识符。</returns>
    public static long CreateService<T>()
        where T : ServiceBase, new()
    {
        return CreateService<T>(default);
    }

    internal static long CreateService<T>(ServiceBootstrapper? serviceBootstrapper)
        where T : ServiceBase, new()
    {
        var serviceId = ServiceManager.Instance.CreateService<T>();
        Send(serviceId, ProtoBase.ServiceStart, serviceBootstrapper);
        return serviceId;
    }

    /// <summary>
    /// 创建指定类型的唯一服务实例（进程内唯一）。
    /// </summary>
    /// <typeparam name="T">要创建的唯一服务类型，必须继承自 <see cref="ServiceBase"/> 且具有无参数构造函数。</typeparam>
    /// <returns>新创建服务的唯一标识符。</returns>
    public static long CreateUniqueService<T>() where T : ServiceBase, IKnownService, new()
    {
        var serviceId = GetUniqueService<T>();
        if (serviceId != 0)
        {
            return serviceId;
        }
        var serviceGroup = ActorThreadScope.ServiceGroup;
        serviceId = ResolveUniqueServiceId<T>(serviceGroup.WorkerId);
        ServiceManager.Instance.CreateUniqueService<T>(serviceId);
        Send(serviceId, ProtoBase.ServiceStart, default(ServiceBootstrapper));


        return serviceId;
    }

    /// <summary>
    /// 获取指定工作节点的唯一服务的标识符，不依赖服务是否已经创建，
    /// </summary>
    /// <typeparam name="T">服务类型</typeparam>
    /// <param name="workerId">工作节点标识</param>
    /// <returns>唯一服务的标识符。</returns>
    public static long ResolveUniqueServiceId<T>(long workerId) where T : IKnownService
    {
        var name = typeof(T).FullName!;
        var sequence = ServiceSequenceResolver.Instance.ResolveSequence(name);
        ThrowHelper.ThrowIfNull(sequence);
        var serviceId = ServiceConfig.SnowflakeInfo.BuildId(0, workerId, (long)sequence);
        return serviceId;
    }

    /// <summary>
    /// 获取已注册的唯一服务的标识符。
    /// </summary>
    /// <typeparam name="T">唯一服务的类型。</typeparam>
    /// <returns>唯一服务的标识符。</returns>
    public static long GetUniqueService<T>() where T : ServiceBase, IKnownService
    {
        var serviceId = ServiceManager.Instance.GetUniqueService<T>();
        return serviceId;
    }

    /// <summary>
    /// 关闭指定服务 ID 列表中的所有服务。
    /// </summary>
    /// <param name="serviceIdList">要关闭的服务 ID 列表。</param>
    public static void CloseService(List<long> serviceIdList)
    {
        foreach (long serviceId in serviceIdList)
        {
            var proxy = GetServiceProxy<ServiceBaseProxy>(serviceId);
            proxy.ExecuteServiceClose().Coroutine();
        }
    }

    /// <summary>
    /// 获取指向指定服务的强类型代理实例。
    /// </summary>
    /// <typeparam name="TProxy">代理接口类型，必须实现 <see cref="IServiceProxy"/>。</typeparam>
    /// <param name="serviceId">目标服务的唯一标识符。</param>
    /// <returns>强类型代理实例。</returns>
    public static TProxy GetServiceProxy<TProxy>(long serviceId) where TProxy : IServiceProxyBase
    {
        var create = ProxyFactory<TProxy>.Create;
        if (create == null)
        {
            RuntimeHelpers.RunClassConstructor(typeof(TProxy).TypeHandle);
            create = ProxyFactory<TProxy>.Create;
        }
        return create.Invoke(serviceId);
    }

    /// <summary>
    /// 获取指向指定服务的强类型代理实例，并注入自定义的 <see cref="IMessageInvoker"/>。
    /// </summary>
    /// <typeparam name="T">代理接口类型，必须实现 <see cref="IServiceProxy"/>。</typeparam>
    /// <param name="serviceId">目标服务的唯一标识符。</param>
    /// <param name="messageInvoker">用于发送消息的自定义调用器。</param>
    /// <returns>强类型代理实例。</returns>
    public static T GetServiceProxy<T>(long serviceId, IMessageInvoker messageInvoker) where T : class, IServiceProxyBase
    {
        var create = ProxyFactory<T>.CreateWithInvoker;
        if (create == null)
        {
            RuntimeHelpers.RunClassConstructor(typeof(T).TypeHandle);
            create = ProxyFactory<T>.CreateWithInvoker;
        }
        return create.Invoke(serviceId, messageInvoker);
    }

    /// <summary>
    /// 将指定的操作投递到当前 Actor 的消息队列中，在下一帧执行。
    /// </summary>
    /// <param name="action">要执行的操作。</param>
    public static void NextFrame(Action action)
    {
        SynchronizationContextHelper
        .GetSynchronization<ActorSynchronizationContext>()!
        .Post(action);
    }

    /// <summary>
    /// 创建一个下一帧完成的 <see cref="ZFTask"/>，可用于异步等待下一帧。
    /// </summary>
    /// <returns>一个将在下一帧完成的 <see cref="ZFTask"/>。</returns>
    public static ZFTask NextFrame()
    {
        var task = ZFTask.CreateZFTask();
        NextFrame(task.SetResult);
        return task;
    }

    ///// <summary>
    ///// 为指定名称绑定一个服务 ID，便于通过名称查找服务。
    ///// </summary>
    ///// <param name="name">服务名称。</param>
    ///// <param name="serviceId">服务 ID。</param>
    ///// <returns>如果设置成功返回 <c>true</c>，否则返回 <c>false</c>。</returns>
    //public static bool SetService(string name, long serviceId)
    //{
    //    return ServiceManager.Instance.SetService(name, serviceId);
    //}

    //internal static long GetServiceIdByName(string name)
    //{
    //    return ServiceManager.Instance.GetServiceIdByName(name);
    //}

    internal static void WriterHeander(ref MessagePackWriter writer,
        long serviceId, long msgSeq, int proto,
        IMessageHeader header)
    {
        writer.Write(serviceId);
        writer.Write(msgSeq);
        writer.Write(proto);
        header.WriteTo(ref writer);
        writer.Flush();
    }

    internal static (long, long, int, IMessageHeader) ReadHeander(ref MessagePackReader reader)
    {
        var serviceId = reader.ReadInt64();
        var mesSeq = reader.ReadInt64();
        var proto = reader.ReadInt32();
        var header = MessageHeader.Rent();
        header.ReadFrom(ref reader);
        return (serviceId, mesSeq, proto, header);
    }

    internal static void TryResponseException(long serviceId, long rpcId, Exception e)
    {
        if (e is ProxarServiceRpcException ex)
        {
            TryResponseException(serviceId, rpcId, ex.Code, ex.Message);
            return;
        }
        TryResponseException(serviceId, rpcId, RpcCode.CommonFail, e.Message);
    }

    internal static void TryResponseException(long serviceId, long rpcId, RpcCode code, string msg)
    {
        if (rpcId == 0)
        {
            return;
        }
        if (serviceId == 0)
        {
            return;
        }
        var header = MessageHeader.Rent();
        header.Set(HeaderSlot.Seq, rpcId);
        Service.Send(serviceId, ProtoBase.RpcCallbackError, code, msg, header: header);

    }


    /// <summary>
    /// 获取消息调用器；传入 null 时返回默认的 <see cref="Service.MessageInvoker"/>。
    /// </summary>
    /// <remarks>
    /// 框架使用，外部不要使用。
    /// </remarks>
    /// <param name="messageInvoker">自定义消息调用器。</param>
    /// <returns>传入的调用器或默认调用器。</returns>
    [ExcludeFromDoc]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IMessageInvoker GetMessageInvokerOrDefault(IMessageInvoker messageInvoker)
    {
        if (messageInvoker != null)
        {
            return messageInvoker;
        }
        return Service.MessageInvoker;
    }

    /// <summary>
    /// 获取外部代理消息调用器；传入 null 时返回 <see cref="ExternalProxyConfig.MessageInvoker"/>。
    /// </summary>
    /// <remarks>
    /// 框架使用，外部不要使用。
    /// </remarks>
    /// <param name="messageInvoker">自定义消息调用器。</param>
    /// <returns>传入的调用器或外部代理默认调用器。</returns>
    [ExcludeFromDoc]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static IMessageInvoker GetExternalMessageInvokerOrDefault(IMessageInvoker messageInvoker)
    {
        if (messageInvoker != null)
        {
            return messageInvoker;
        }
        return ExternalProxyConfig.MessageInvoker;
    }
}