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
/// 服务缺少指定的协议号时抛出。
/// </summary>
public class ServiceProtoMissingException : ProxarServiceRpcException
{
    /// <summary>
    /// 缺少该协议号的服务名
    /// </summary>
    public string? ServiceName { get; }

    /// <summary>
    /// 缺少该协议号的服务 ID。
    /// </summary>
    public long ServiceId { get; }

    /// <summary>
    /// 发起调用的服务 ID。
    /// </summary>
    public long FromServiceId { get; }

    /// <summary>
    /// 缺失的协议号。
    /// </summary>
    public int Proto { get; }

    /// <summary>
    /// 返回 <see cref="RpcCode.NotFoundProto"/>。
    /// </summary>
    public override RpcCode Code => RpcCode.NotFoundProto;

    /// <summary>
    /// 使用异常消息初始化。
    /// </summary>
    /// <param name="message">异常消息。</param>
    public ServiceProtoMissingException(string message) : base(message)
    {

    }

    /// <summary>
    /// 使用服务信息与缺失的协议号初始化异常。
    /// </summary>
    /// <param name="serviceName">缺少该协议号的服务名。</param>
    /// <param name="nowServiceId">缺少该协议号的服务 ID。</param>
    /// <param name="fromServiceId">发起调用的服务 ID。</param>
    /// <param name="proto">缺失的协议号。</param>
    public ServiceProtoMissingException(string serviceName, long nowServiceId, long fromServiceId, int proto)
        : base($"Service '{serviceName}({nowServiceId})' missing proto '{proto}', from '{fromServiceId}'.")
    {
        this.ServiceName = serviceName;
        this.ServiceId = nowServiceId;
        this.FromServiceId = fromServiceId;
        this.Proto = proto;
    }
}