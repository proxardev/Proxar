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
using Proxar.ServiceCore.Rpc;
namespace Proxar.ServiceCore;



internal sealed class PendingTable<T> : IPendingTable
{
    private readonly Dictionary<long, RpcPendingData<T>> _map = new();

    private long serviceId = 0;

    public PendingTable(long serviceId)
    {
        this.serviceId = serviceId;
    }

    internal void Add(long rpcId, RpcPendingData<T> rpcCheckData) => _map[rpcId] = rpcCheckData;

    //public bool TrySet(long rpcId, IServiceMessage msg)
    //{
    //    var vts = _map!.GetValueOrDefault(rpcId);
    //    _map.Remove(rpcId);
    //    if (vts != null)
    //    {
    //        T value = msg.DeserializeArgs<T>();
    //        vts.SetResult(value);
    //        //_pool.Enqueue(vts);
    //        return true;
    //    }
    //    return false;
    //}
    //public bool TrySetException(long rpcId, Exception exception)
    //{
    //    var vts = _map!.GetValueOrDefault(rpcId);
    //    _map.Remove(rpcId);
    //    if (vts != null)
    //    {
    //        vts.SetException(exception);
    //        //_pool.Enqueue(vts);
    //        return true;
    //    }
    //    return false;
    //}

    //public ZFTask<T>? PopPendingResultTask(long rpcId)
    //{
    //    var ts = _map!.GetValueOrDefault(rpcId);
    //    _map.Remove(rpcId);
    //    return ts;
    //}

    public void SetResult(long rpcId, IServiceMessage msg)
    {
        if (!this._map.Remove(rpcId, out var data))
        {
            return;
        }
        var task = data.Task;
        T value = msg.DeserializeArgs<T>();
        task.SetResult(value);
    }

    public void SetException(long rpcId, Exception ex)
    {
        if (!this._map.Remove(rpcId, out var cache))
        {
            return;
        }
        var task = cache.Task;
        task.SetException(ex);
    }

    public void SetException(long rpcId, RpcCode code, string exceptionMessage)
    {
        if (!this._map.Remove(rpcId, out var cache))
        {
            return;
        }
        var task = cache.Task;
        exceptionMessage = $"{exceptionMessage}-ExtInfo:({cache.ServiceName}.{cache.MethodName})";
        if (RpcExceptionFactory.TryCreate(code, exceptionMessage, out var rpcException))
        {
            task.SetException(rpcException!);
        }
        else
        {
            var exception = new Exception(exceptionMessage);
            task.SetException(exception);
        }
    }

    public void SetTimeout(long rpcId, long elapsedSeconds)
    {
        if (!this._map.Remove(rpcId, out var data))
        {
            return;
        }
        var task = data.Task;
        var serviceId = ActorThreadScope.Service;
        var ex = new ServiceRpcTimeoutException(this.serviceId, data.ToServiceId, rpcId, data.ServiceName, data.MethodName, elapsedSeconds);
        task.SetException(ex);
    }
}
