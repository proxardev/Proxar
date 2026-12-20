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
/// 声明为知名服务。
/// 
/// <para>
/// 当未使用 <see cref="Proxar.ServiceCore.KnownServiceAttribute"/> , 将自动生成知名序列号。
/// </para>
/// <para>
/// 当使用 <see cref="Proxar.ServiceCore.KnownServiceAttribute"/> , 将使用该特性指定的序列号。
/// </para>
/// </summary>
public interface IKnownService
{

#if NET10_0_OR_GREATER

    /// <summary>
    /// 获取知名服务的序列Id
    /// </summary>
    /// <returns></returns>
    abstract static int GetKnownServiceSequenceId();

#endif
}
