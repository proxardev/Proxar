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

internal static class RpcConfig
{
    public static bool IsLocalRpcCheckTimeout { get; internal set; } = true;
    public static long GlobalRpcTimeoutSeconds { get; internal set; } = 60;
}

/// <summary>
/// RPC 配置生成器。
/// </summary>
public class RpcConfigBuilder
{
    private List<Action> Actions = new List<Action>();


    /// <summary>
    /// 设置本地 RPC 是否检查超时；为 false 时本地调用不抛超时异常。
    /// </summary>
    /// <param name="check">是否检查超时。</param>
    /// <returns>当前配置生成器。</returns>
    public RpcConfigBuilder ConfigureLocalRpcCheckTimeout(bool check)
    {
        var action = () =>
        {
            RpcConfig.IsLocalRpcCheckTimeout = check;
        };
        Actions.Add(action);
        return this;
    }

    /// <summary>
    /// 设置全局 RPC 超时秒数。
    /// </summary>
    /// <param name="timeoutSeconds">超时秒数，默认 60。</param>
    /// <returns>当前配置生成器。</returns>
    public RpcConfigBuilder ConfigureGlobalRpcTimeoutSeconds(long timeoutSeconds)
    {
        var action = () =>
        {
            RpcConfig.GlobalRpcTimeoutSeconds = timeoutSeconds;
        };
        Actions.Add(action);
        return this;
    }

    internal void Apply()
    {
        foreach (var action in Actions)
        {
            action.Invoke();
        }
    }
}