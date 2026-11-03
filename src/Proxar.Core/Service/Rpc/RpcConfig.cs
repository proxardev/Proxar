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

public static class RpcConfig
{
    public static bool IsLocalRpcCheckTimeout { get; internal set; } = true;
    public static long GlobalRpcTimeoutSeconds { get; internal set; } = 60;
}

public class RpcConfigBuilder
{
    private List<Action> Actions = new List<Action>();


    public RpcConfigBuilder ConfigureLocalRpcCheckTimeout(bool check)
    {
        var action = () =>
        {
            RpcConfig.IsLocalRpcCheckTimeout = check;
        };
        Actions.Add(action);
        return this;
    }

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