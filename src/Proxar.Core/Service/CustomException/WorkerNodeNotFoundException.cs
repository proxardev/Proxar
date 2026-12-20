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
/// 工作节点未找到，或无法找到有效的工作节点时抛出。
/// </summary>
public class WorkerNodeNotFoundException : ProxarServiceRpcException
{
    /// <summary>
    /// 目标服务的 ID。
    /// </summary>
    public long ServiceId { get; }

    /// <summary>
    /// 工作节点 ID；无效时小于等于 0。
    /// </summary>
    public long WorkerId { get; }

    /// <summary>
    /// 使用目标服务 ID 和工作节点 ID 初始化异常。
    /// </summary>
    /// <param name="serviceId">目标服务 ID。</param>
    /// <param name="workerId">工作节点 ID。</param>
    public WorkerNodeNotFoundException(long serviceId, long workerId) : base($"Worker '{workerId}' for service '{serviceId}' was not found.")
    {
        this.ServiceId = serviceId;
        this.WorkerId = workerId;
    }

    /// <summary>
    /// 返回 <see cref="RpcCode.WorkerNodeNotFound"/>。
    /// </summary>
    public override RpcCode Code => RpcCode.WorkerNodeNotFound;
}