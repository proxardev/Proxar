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


using Proxar.Abstractions.Service;

namespace Proxar.ServiceCore;

/// <summary>
/// 指定外部代理Id值，值范围应为 <see cref="ServiceConst.AppointProxyIdStart"/> - <see cref="ServiceConst.AppointProxyIdEnd"/>
/// </summary>
/// <remarks>
/// 外部代理id一般为自动生成，当自动生成发生冲突时，可使用本特性专门指定另外的代理Id
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class ExternalProxyIdAttribute : Attribute
{
    /// <summary>
    /// 获取指定的外部代理的唯一标识符（ProxyId）。
    /// </summary>
    /// <remarks>
    /// 该 ID 应与 <c>ModuleExternalProxyPreId</c>（在 .csproj 中配置）组合成最终路由 ID。
    /// </remarks>
    public int ProxyId { get; }

    /// <summary>
    /// 使用指定的外部代理标识符初始化 <see cref="ExternalProxyIdAttribute"/> 的新实例。
    /// </summary>
    /// <param name="proxyId">外部代理的唯一标识符，在当前模块内唯一。</param>
    public ExternalProxyIdAttribute(int proxyId)
    {
        ProxyId = proxyId;
    }
}