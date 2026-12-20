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

namespace Proxar.ServiceCore.Rpc;

/// <summary>
/// 封装 RPC 调用的结果或失败信息。
/// </summary>
/// <typeparam name="T">返回值类型。</typeparam>
public struct RpcResult<T>
{
    /// <summary>
    /// 调用成功时的返回值；失败时为默认值。
    /// </summary>
    public T? Value { get; private set; } = default(T);

    /// <summary>
    /// 调用结果码。
    /// </summary>
    public RpcCode Code { get; private set; }

    /// <summary>
    /// 调用失败时的异常；成功时为 null。
    /// </summary>
    public Exception? Exception { get; private set; } = null;

    internal RpcResult(T value)
    {
        this.Value = value;
        this.Code = RpcCode.Success;
    }

    internal RpcResult(ProxarServiceRpcException ex)
    {
        this.Code = ex.Code;
        this.Exception = ex;
    }

    internal RpcResult(RpcCode code, Exception ex)
    {
        this.Code = code;
        this.Exception = ex;
    }
}