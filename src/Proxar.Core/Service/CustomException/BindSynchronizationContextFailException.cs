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


namespace Proxar.ServiceCore.CustomException;

/// <summary>
/// 绑定同步上下文失败时抛出，通常是对象未在服务同步上下文中创建。
/// </summary>
public class BindSynchronizationContextFailException : Exception
{
    private string? objName;

    /// <summary>
    /// 使用绑定失败的对象名初始化异常。
    /// </summary>
    /// <param name="objName">绑定失败的对象名。</param>
    public BindSynchronizationContextFailException(string? objName)
        : base($"Failed to bind synchronization context for '{objName}': no service synchronization context on current thread.")
    {
        this.objName = objName;
    }
}