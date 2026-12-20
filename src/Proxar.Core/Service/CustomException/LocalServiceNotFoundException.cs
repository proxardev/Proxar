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


using Proxar.ServiceCore.Interfaces;
using Proxar.ServiceCore.Rpc;

namespace Proxar.ServiceCore.CustomException;

/// <summary>
/// 本地服务未找到时抛出。
/// </summary>
public class LocalServiceNotFoundException : ProxarServiceRpcException
{

    /// <summary>
    /// 发起调用的服务 ID。
    /// </summary>
    public long FromServiceId { get; }

    /// <summary>
    /// 目标服务 ID。
    /// </summary>
    public long ToServiceId { get; }

    /// <summary>
    /// RPC 调用 ID。
    /// </summary>
    public long RpcId { get; }

    /// <summary>
    /// 使用异常消息初始化。
    /// </summary>
    /// <param name="message">异常消息。</param>
    public LocalServiceNotFoundException(string message) : base(message) { }

    /// <summary>
    /// 使用目标服务 ID、代理 ID 与服务消息初始化异常。
    /// </summary>
    /// <param name="toService">目标服务 ID。</param>
    /// <param name="proxyId">代理 ID。</param>
    /// <param name="serviceMessage">服务消息。</param>
    public LocalServiceNotFoundException(long toService, long proxyId, IServiceMessage serviceMessage) :
        base($"rpc from {serviceMessage.GetFromServiceId()} to {toService}, proxyId {proxyId}, local service not found. ")
    {
        this.FromServiceId = serviceMessage.GetFromServiceId();
        this.ToServiceId = toService;
        this.RpcId = serviceMessage.GetSeq();
    }

    /// <summary>
    /// 返回 <see cref="RpcCode.LocalServiceNotFound"/>。
    /// </summary>
    public override RpcCode Code => RpcCode.LocalServiceNotFound;
}