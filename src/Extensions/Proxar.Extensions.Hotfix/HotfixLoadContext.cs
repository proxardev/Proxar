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


using System.Reflection;
using System.Runtime.Loader;

namespace Proxar.Extensions.Hotfix;

internal class HotfixLoadContext : AssemblyLoadContext
{
    private readonly string _mainAssemblyPath;

    public HotfixLoadContext(string mainAssemblyPath)
        : base(isCollectible: true)
    {
        _mainAssemblyPath = mainAssemblyPath;
    }

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        // 优先从默认上下文加载所有依赖
        // 避免补丁依赖的程序集被加载多次
        try
        {
            var result = Default.LoadFromAssemblyName(assemblyName);
            return result;
        }
        catch
        {
            // 如果默认上下文中没有（比如补丁自己的程序集），才从文件加载
            string? dir = Path.GetDirectoryName(_mainAssemblyPath);
            if (dir != null)
            {
                string path = Path.Combine(dir, assemblyName.Name + ".dll");
                if (File.Exists(path))
                {
                    return LoadFromAssemblyPath(path);
                }
            }
            return null;
        }
    }
}