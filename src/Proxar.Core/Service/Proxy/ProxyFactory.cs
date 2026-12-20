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
using Proxar.ServiceCore.Interfaces;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace Proxar.ServiceCore;





/// <summary>
/// 
/// </summary>
/// <typeparam name="TProxy">The type of the proxy.</typeparam>
[ExcludeFromDoc]
[EditorBrowsable(EditorBrowsableState.Never)]
public static class ProxyFactory<TProxy> where TProxy : IServiceProxyBase
{
    [AllowNull]
    internal static Func<long, TProxy> Create { get; private set; }
    [AllowNull]
    internal static Func<long, IMessageInvoker, TProxy> CreateWithInvoker { get; private set; }

    /// <summary>
    /// Registers the specified factory.
    /// </summary>
    /// <param name="factory">The factory.</param>
    [ExcludeFromDoc]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void Register(Func<long, TProxy> factory)
    {
        Create = factory;
    }

    /// <summary>
    /// Registers the create with invoker.
    /// </summary>
    /// <param name="factory">The factory.</param>
    [ExcludeFromDoc]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public static void RegisterCreateWithInvoker(Func<long, IMessageInvoker, TProxy> factory)
    {
        CreateWithInvoker = factory;
    }

}
