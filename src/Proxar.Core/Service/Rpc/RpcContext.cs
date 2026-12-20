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

using Proxar.CustomAttribute;
using System.ComponentModel;

namespace Proxar.ServiceCore.Rpc;

/// <summary>
/// 
/// </summary>
[ExcludeFromDoc]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class RpcContext
{
    /// <summary>
    /// Sets the specified service name.
    /// </summary>
    /// <param name="serviceName">Name of the service.</param>
    /// <param name="methodName">Name of the method.</param>
    [ExcludeFromDoc]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Set(string serviceName, string methodName)
    {
        ActorThreadScope.RpcServiceName = serviceName;
        ActorThreadScope.RpcMethodName = methodName;
    }


}