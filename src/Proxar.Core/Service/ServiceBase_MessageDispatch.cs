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


using Proxar.ServiceCore.CustomException;
using Proxar.ServiceCore.Interfaces;
using Proxar.ServiceCore.Message;
using Proxar.ServiceCore.Router;
using Proxar.ServiceCore.Rpc;
using Proxar.Tasks;
using Proxar.Time;
using Proxar.Utilities;
using System.Net.Sockets;
namespace Proxar.ServiceCore;

public abstract partial class ServiceBase
{

    private IServiceMessage? curMessage;
    private long curMsgSourceServiceId;
    private long curMsgSeq;
    private readonly Dictionary<long, Type> _msgSeq2TypeTable = new();

    private Dictionary<Type, IPendingTable> penddingTable = new();
    private Dictionary<long, IPendingTable> mesSeq2penddingTable = new();


    private PendingTable<T> GetTable<T>()
    {
        var type = typeof(T);
        if (!penddingTable.ContainsKey(type))
        {
            penddingTable[type] = new PendingTable<T>(this.GetServiceId());
        }
        return (penddingTable[type] as PendingTable<T>)!;
    }

    internal ZFTask<T> SetPendingTable<T>(long toServiceId, long rpcId)
    {
        CheckSetRpcTimeoutChecker(toServiceId, rpcId);
        var table = GetTable<T>();
        var task = ZFTask<T>.CreateZFTask();
        //this.SetMsgCallResultType(msgSeq, typeof(T));
        var rpcData = new RpcPendingData<T>()
        {
            ServiceName = ActorThreadScope.RpcServiceName!,
            MethodName = ActorThreadScope.RpcMethodName!,
            ToServiceId = toServiceId,
            Task = task,
        };

        table.Add(rpcId, rpcData);
        mesSeq2penddingTable[rpcId] = table;
        //RpcCheckTimer.Current.Enqueue(rpcId, FrameTimeHelper.GetSeconds() + 60);
        return task;
    }

    internal IPendingTable? PopPendingTableByMsgSeq(long msgSeq)
    {
        var table = mesSeq2penddingTable!.GetValueOrDefault(msgSeq);

        mesSeq2penddingTable.Remove(msgSeq);
        return table;
    }

    internal bool IsPending(long rpcId)
    {
        return mesSeq2penddingTable.ContainsKey(rpcId);
    }

    private void CheckSetRpcTimeoutChecker(long targetSerivceId, long rpcId)
    {
        if (!RpcConfig.IsLocalRpcCheckTimeout && ServiceRouterHelper.IsLocalService(targetSerivceId))
        {
            return;
        }
        var timeout = ActorThreadScope.RpcTimeout;
        RpcCheckTimer.Current.Enqueue(rpcId, FrameTimeHelper.GetSeconds() + timeout);
    }

    internal void CheckSetRpcException(long rpcId, Exception ex)
    {
        var penddingTable = this.PopPendingTableByMsgSeq(rpcId);
        penddingTable?.SetException(rpcId, ex);
    }

    /// <summary>
    /// 获取当前待处理的 RPC 调用数量。
    /// </summary>
    /// <returns>待处理的调用数量。</returns>
    protected int GetCallWaitCount()
    {
        return this._msgSeq2TypeTable.Count;
    }

    private void Dispatch()
    {
        var msg = this.curMessage!;
        this.curMsgSourceServiceId = msg.GetFromServiceId();
        this.curMsgSeq = msg.GetSeq();
        var proto = msg.GetProto();
        try
        {
            ActorThreadScope.OnBeginTask();
            this.Dispatch(proto, msg);
        }
        catch (Exception e)
        {
            HandleDispatchError(e);
            throw;
        }
        finally
        {
            this.curMessage.CheckReturnOrDispose();
            this.curMessage = default;
            this.curMsgSourceServiceId = 0;
            this.curMsgSeq = 0;
        }
    }

    private void HandleNotExistProto(int proto, IServiceMessage message)
    {
        throw new ServiceProtoMissingException(this.GetType().Name, this.GetServiceId(), this.curMsgSourceServiceId, message.GetProto());
    }

    private void HandleDispatchError(Exception exception)
    {
        TryResponseException(exception);
    }

    private void TryResponseException(Exception exception)
    {
        if (this.curMsgSeq == 0)
        {
            return;
        }
        if (this.curMsgSourceServiceId == 0)
        {
            return;
        }
        Service.TryResponseException(this.curMsgSourceServiceId, this.curMsgSeq, exception);
    }

#pragma warning disable P0004 // 服务方法保留协议约束
#pragma warning disable P0005 // 服务方法保留协议约束

    [ServiceMethod(ProtoBase.ContextAction)]
    private void ExecuteContextAction()
    {
        var msg = this.curMessage as ContextActionMessage;
        try
        {
            msg!.Execute();
        }
        catch (Exception)
        {
            throw;
        }
    }

    [ServiceMethod(ProtoBase.RpcCallBack)]
    private void ExecuteRpcCallBack()
    {
        var msgSeq = this.GetCallBackRpcId(); ;
        this.OnRpcCallBack(msgSeq, this.curMessage!);
    }

    [ServiceMethod(ProtoBase.RpcCallbackError)]
    private void ExecuteRpcCallBackError()
    {
        var msgSeq = this.GetCallBackRpcId(); ;
        this.OnRpcCallBackError(msgSeq, this.curMessage!);
    }

    private long GetCallBackRpcId()
    {
        var msg = this.curMessage;
        if (msg == null)
        {
            return 0;
        }
        return msg.GetHeader().Get(HeaderSlot.Seq);
    }

    [ServiceMethod(ProtoBase.ReceiveSocket)]
    private void ExecuteReceiveSocket()
    {
        //var msg = this.CurMessage as MessageSocket;
        //msg = Assert.AssertNotNull(msg);
        //var socket = msg.socket;
        //this.OnReceiveSocket(socket);
    }

    [ServiceMethod(ProtoBase.ServiceStart)]
    private void ExecuteServiceStart()
    {
        var msg = this.curMessage as Message_ServiceStartUp;
        // 初始化服务
        this.InitService();
        this.SetRunningServiceStatus();
        msg!.Execute(this.serviceId).Coroutine();
    }

    [ServiceMethod(ProtoBase.ServiceClose, true)]
    private async ZFTask<int> ExecuteServiceClose()
    {
        await ZFTask.CompletedTask;
        var reply = this.PackReplyAction<int>()!;
        this.CloseService(reply).Coroutine();
        return 0;
    }

    [ServiceMethod(ProtoBase.ServiceClose2)]
    [ServiceMethodAction(true, true)]
    private void ExecuteServiceClose2(Action<int> reply)
    {
        this.CloseService2();
        reply((int)ServiceStatus.Close);
    }

    [ServiceMethod(ProtoBase.EchoConfirm)]
    private int ExecuteEchoConfirm()
    {
        return 1;
    }

#pragma warning restore P0004 // 服务方法保留协议约束
#pragma warning restore P0005 // 服务方法保留协议约束

    /// <summary>
    /// 获取当前消息头中的目标 ID；没有当前消息或消息头时返回 0。
    /// </summary>
    /// <returns>目标 ID。</returns>
    protected long GetCurrentTargetId()
    {
        var header = this.curMessage?.GetHeader();
        if (header == null)
        {
            return 0;
        }
        return header.Get(HeaderSlot.TargetId);
    }

    /// <summary>
    /// 处理 RPC 回调，将响应结果设置到对应的挂起表中。
    /// </summary>
    /// <param name="msgSeq">消息序列号。</param>
    /// <param name="serviceMessage">包含响应数据的服务消息。</param>
    protected virtual void OnRpcCallBack(long msgSeq, IServiceMessage serviceMessage)
    {
        var penddingTable = this.PopPendingTableByMsgSeq(msgSeq);
        penddingTable?.SetResult(msgSeq, serviceMessage);
    }

    /// <summary>
    /// 处理 RPC 回调异常，将异常信息设置到对应的挂起表中。
    /// </summary>
    /// <param name="msgSeq">消息序列号。</param>
    /// <param name="serviceMessage">包含异常信息的服务消息。</param>
    protected virtual void OnRpcCallBackError(long msgSeq, IServiceMessage serviceMessage)
    {
        var (code, exceptionMsg) = serviceMessage.DeserializeArgs<Proxar.ServiceCore.Rpc.RpcCode, System.String>();
        var penddingTable = this.PopPendingTableByMsgSeq(msgSeq);
        penddingTable?.SetException(msgSeq, code, exceptionMsg);
    }

    private void InitService()
    {
        this.actorSynchronizationContext
            .InitActorSynchronizationContext();
    }

    private async ZFTask CloseService(Action<int> reply)
    {
        if (this.IsServiceStatus(ServiceStatus.WaitClose))
        {
            reply((int)ServiceStatus.WaitClose);
            return;
        }
        this.SetWaitCloseServiceStatus();
        await this.OnCloseService();

        var proxy = Service.GetServiceProxy<ServiceBaseProxy>(this.GetServiceId());


        // 发送一个消息，回应后，立即执行退出
        // 回应则说明此前的队列内容执行完了，后续的内容不再理会
        await proxy.ExecuteEchoConfirm();

        // 清理
        this.ClearAllMessage();
        // 插入最后的关闭消息，执行最后的关闭逻辑
        proxy.Queue0Raw.ExecuteServiceClose2(reply);

    }

    private void CloseService2()
    {
        // 让本线程继续读取多一次消息。将会读取到空消息，解除对本服务的继续消费
        this.willConsumeCount++;
        this.SetCloseServiceStatus();
        ServiceManager.Instance.RemoveService(this.GetServiceId());
        this.ClearService();
    }


    internal void ClearService()
    {
        this.ClearAllMessage();
        this.actorSynchronizationContext.CloseServiceHandler();
    }


    private void OnReceiveSocket(Socket socket)
    {
        throw new NotImplementedException();
    }

    /// <summary>
    /// 当服务进入关闭流程时调用，派生类可重写此方法执行自定义清理逻辑。
    /// </summary>
    /// <returns>一个表示异步关闭操作的 <see cref="ZFTask"/>。</returns>
    protected virtual async ZFTask OnCloseService()
    {
        await ZFTask.CompletedTask;
    }


    private void Reply<T>(T result)
    {
        var fromServiceId = this.curMsgSourceServiceId;
        if (fromServiceId == 0)
        {
            return;
        }
        var mesSeq = this.curMsgSeq;
        this.curMsgSeq = 0;
        this.curMsgSourceServiceId = 0;
        this.DoReply(fromServiceId, mesSeq, result);
    }

    private void DoReply<T>(long targetServiceId, long msgSeq, T result)
    {
        if (targetServiceId == 0)
        {
            return;
        }
        var header = MessageHeader.Rent();
        header.Set(HeaderSlot.Seq, msgSeq);
        Service.Send(targetServiceId, ProtoBase.RpcCallBack, result, header: header);

    }

    private Action<T>? PackReplyAction<T>()
    {
        var serviceId = this.curMsgSourceServiceId;
        var msgSeq = this.curMsgSeq;
        this.curMsgSeq = 0;
        this.curMsgSourceServiceId = 0;

        Action<T> action = (result) =>
        {
            this.DoReply(serviceId, msgSeq, result);
        };
        return action;
    }


    internal void ReplyRaw<T>(T? result)
    {
        var fromServiceId = this.curMsgSourceServiceId;
        if (fromServiceId == 0)
        {
            return;
        }
        var mesSeq = this.curMsgSeq;
        this.curMsgSeq = 0;
        this.curMsgSourceServiceId = 0;
        this.DoReplyRaw(fromServiceId, mesSeq, result);
    }

    private void DoReplyRaw<T>(long targetServiceId, long msgSeq, T result)
    {
        if (targetServiceId == 0)
        {
            return;
        }
        var header = MessageHeader.Rent();
        header.Set(HeaderSlot.Seq, msgSeq);
        Service.SendRaw(targetServiceId, ProtoBase.RpcCallBack, result, header: header);

    }

    internal Action<T>? PackReplyActionRaw<T>()
    {
        var serviceId = this.curMsgSourceServiceId;
        if (serviceId == 0)
        {
            return null;
        }
        var msgSeq = this.curMsgSeq;
        this.curMsgSeq = 0;
        this.curMsgSourceServiceId = 0;

        Action<T> action = (result) =>
        {
            this.DoReplyRaw(serviceId, msgSeq, result);
        };
        return action;
    }

    /// <summary>
    /// 获取当前消息的来源服务 ID，用于在协议方法中构造 RPC 响应。
    /// </summary>
    /// <returns>来源服务的唯一标识符。</returns>
    protected internal long GetResponseServiceId()
    {
        return this.curMsgSourceServiceId;
    }

    /// <summary>
    /// 获取当前消息的序列号（MsgSeq），用于在协议方法中构造 RPC 响应头。
    /// </summary>
    /// <returns>当前消息的序列号。</returns>
    protected internal long GetResponseMsgIdx()
    {
        return this.curMsgSeq;
    }



    //public MessagePackReader GetUnpackReader()
    //{
    //    if (CurMessage is IServiceMessageReadOnlySequence readOnlySequence)
    //    {
    //        return new MessagePackReader(readOnlySequence.GetReadOnlySequence());
    //    }
    //    var reader = new MessagePackReader(CurMessage!.GetReadOnlyMemory());
    //    return reader;
    //}

    // 1 个参数
    //public Message PackAsync<T0>(int proto, T0 t0)
    //{
    //    var writer = PackHeader();
    //    writer.Write(proto);
    //    writer.Flush();

    //    MessagePackSerializer.Serialize(buf, t0);


    //    return new Message(new ArraySegment<byte>(buf.WrittenMemory.ToArray()));
    //}
    //public static Message Pack<T0>(long source, long index, int proto, T0 t0)
    //{
    //    var buf = new ArrayBufferWriter<byte>();
    //    var writer = new MessagePackWriter(buf);
    //    writer.Write(proto);
    //    writer.Flush();
    //    MessagePackSerializer.Serialize(buf, t0);


    //    return new Message(new ArraySegment<byte>(buf.WrittenMemory.ToArray()));
    //}

}