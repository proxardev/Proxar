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


using Proxar.AppHost.Interfaces;
using Proxar.ServiceCore;

namespace Proxar.AppHost.ServiceGroup.Extensions;

public static class ServiceGroupExtensions
{

    /// <summary>
    /// 在当前服务组上下文中执行指定操作，确保操作执行期间 <see cref="ActorThreadScope"/> 中的服务组引用正确。
    /// 操作完成后自动恢复原有的服务组上下文，即使发生异常也会恢复。
    /// </summary>
    /// <param name="action">要执行的操作。</param>
    public static IServiceGroup ServiceGroupExecute(this IServiceGroup self, Action action)
    {
        var group = ActorThreadScope.ServiceGroup;
        try
        {
            ActorThreadScope.ThreadServiceGroup = self;
            action.Invoke();
            return self;
        }
        catch (Exception)
        {
            ActorThreadScope.ThreadServiceGroup = group;
            throw;
        }
        finally
        {
            ActorThreadScope.ThreadServiceGroup = group;
        }
    }
}