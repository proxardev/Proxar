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

namespace Proxar.ServiceCore.Rpc;

/// <summary>
/// RPC 调用结果码。
/// </summary>
public enum RpcCode
{
    /// <summary>
    /// 调用成功。
    /// </summary>
    Success = 0,

    /// <summary>
    /// 通用失败。
    /// </summary>
    CommonFail,

    /// <summary>
    /// 本地服务未找到。
    /// </summary>
    LocalServiceNotFound,

    /// <summary>
    /// 服务未找到。
    /// </summary>
    ServiceNotFound,

    /// <summary>
    /// 协议号未找到。
    /// </summary>
    NotFoundProto,

    /// <summary>
    /// 工作节点未找到。
    /// </summary>
    WorkerNodeNotFound,

    /// <summary>
    /// 调用超时。
    /// </summary>
    Timeout,
}