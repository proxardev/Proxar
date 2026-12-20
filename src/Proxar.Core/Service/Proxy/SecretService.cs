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


using Proxar.Core;
using Proxar.CustomAttribute;
using Proxar.ServiceCore.Interfaces;
using System.ComponentModel;

namespace Proxar.ServiceCore;


/// <summary>
/// 外部不应使用
/// </summary>
[ExcludeFromDoc]
[EditorBrowsable(EditorBrowsableState.Never)]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Proxar.RestrictedAccess", "P1021:禁止引用被 [RestrictedAccess] 标记的入口", Justification = "<挂起>")]
public partial class SecretService : Singleton<SecretService>, ISecretService
{
}
