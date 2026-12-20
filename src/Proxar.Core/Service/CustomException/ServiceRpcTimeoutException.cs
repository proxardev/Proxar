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


using Proxar.ServiceCore.Rpc;

namespace Proxar.ServiceCore.CustomException;

/// <summary>
/// RPC 调用超时时抛出。
/// </summary>
public class ServiceRpcTimeoutException : ProxarServiceRpcException
{
    /// <summary>
    /// 发起调用的服务 ID。
    /// </summary>
    public long ServiceId { get; }

    /// <summary>
    /// 超时的 RPC 调用 ID。
    /// </summary>
    public long RpcId { get; }

    /// <summary>
    /// 目标服务 ID。
    /// </summary>
    public long ToServiceId { get; }

    /// <summary>
    /// 目标服务名
    /// </summary>
    public string? ToServiceName { get; }

    /// <summary>
    /// 目标方法名
    /// </summary>
    public string? ToMethod { get; }

    /// <summary>
    /// 超时前已经过的秒数。
    /// </summary>
    public long Elapsed { get; }

    /// <summary>
    /// 使用异常消息初始化。
    /// </summary>
    /// <param name="message">异常消息。</param>
    public ServiceRpcTimeoutException(string message) : base(message) { }

    /// <summary>
    /// 使用调用信息与经过秒数初始化异常。
    /// </summary>
    /// <param name="serviceId">发起调用的服务 ID。</param>
    /// <param name="toServiceId">目标服务 ID。</param>
    /// <param name="rpcId">RPC 调用 ID。</param>
    /// <param name="serviceName">目标服务名。</param>
    /// <param name="methodName">目标方法名。</param>
    /// <param name="elapsed">超时前已经过的秒数。</param>
    public ServiceRpcTimeoutException(long serviceId, long toServiceId, long rpcId, string? serviceName, string? methodName, long elapsed) :
        base($"rpc from {serviceId} to {toServiceId}, rpcId {rpcId}, call {serviceName}-{methodName} timeout, after {elapsed} seconds")
    {
        this.ServiceId = serviceId;
        this.RpcId = rpcId;
        this.ToServiceId = toServiceId;
        this.ToServiceName = serviceName;
        this.ToMethod = methodName;
        this.Elapsed = elapsed;
    }

    /// <summary>
    /// 返回 <see cref="RpcCode.Timeout"/>。
    /// </summary>
    public override RpcCode Code => RpcCode.Timeout;
}