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

namespace Proxar.ServiceCore.Interfaces;


/// <summary>
/// 标记一个服务类为外部可访问的服务，默认情况下。
/// 源生成器会为此类生成对应的外部代理（ExternalProxy），供客户端或其他外部系统进行远程调用。
/// </summary>
/// <remarks>
/// 标记了此特性的服务还必须使用 <see cref="ServiceMethodExportAttribute"/> 标记需要导出的具体协议方法。
/// </remarks>
/// <remarks>
/// 特殊需求下，可使用 <see cref="ExternalProxyIdAttribute"/> 标记专属代理Id，详情见 <see cref="ExternalProxyIdAttribute"/> 描述。
/// </remarks>
public interface IExternalService
{

}