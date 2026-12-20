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
/// 单次 RPC 调用的超时参数，用 using 包裹调用，结束后自动还原全局配置。
/// </summary>
public struct RpcArgs : IDisposable
{
    /// <summary>
    /// 还原为全局超时配置。
    /// </summary>
    public void Dispose()
    {
        ActorThreadScope.SpecialRpcTimeout = 0;
    }

    /// <summary>
    /// 设置本次调用的超时秒数。
    /// </summary>
    /// <param name="timeout">超时秒数；为 0 时使用全局配置。</param>
    public void SetTimeout(long timeout)
    {
        ActorThreadScope.SpecialRpcTimeout = timeout;
    }
}