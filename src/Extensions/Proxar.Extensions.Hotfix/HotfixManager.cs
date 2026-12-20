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




using HarmonyLib;
using Proxar.Abstractions;
using System.Reflection;

namespace Proxar.Extensions.Hotfix;
/// <summary>
/// 管理热更新补丁的加载、回滚与版本。
/// </summary>
public class HotfixManager : IVersioned
{
    private readonly Harmony _harmony;
    private int _currentVersion;
    private HotfixLoadContext? _currentLoadContext; // 保存当前加载上下文

    /// <summary>
    /// 当前已应用的补丁版本；未应用补丁时为 0。
    /// </summary>
    public int Version => _currentVersion;

    /// <summary>
    /// 单例的延迟实例。
    /// </summary>
    protected static readonly Lazy<HotfixManager> _lazyInstance =
        new Lazy<HotfixManager>(CreateInstance, true);

    /// <summary>
    /// 获取热更新管理器单例。
    /// </summary>
    public static HotfixManager Instance => _lazyInstance.Value;

    private HotfixManager(string harmonyId = "com.proxar.hotfix")
    {
        _harmony = new Harmony(harmonyId);
        _currentVersion = 0;
    }

    private static HotfixManager CreateInstance() => new HotfixManager();

    /// <summary>
    /// 加载并应用热更新补丁程序集
    /// </summary>
    /// <param name="file">补丁文件路径，不含 .dll 扩展名。</param>
    /// <param name="errorMessage">失败原因；成功时为 null。</param>
    /// <returns>是否应用成功。</returns>
    public bool LoadHotfixPatch(string file, out string? errorMessage)
    {
        errorMessage = null;
        string path = GetHotfixPath(file);

        // 卸载旧的加载上下文（如果存在）
        UnloadCurrentContext();

        // 创建新的加载上下文并加载程序集
        HotfixLoadContext loadContext;
        Assembly asm;
        try
        {
            loadContext = new HotfixLoadContext(path);
            asm = loadContext.LoadFromAssemblyPath(path);
        }
        catch (Exception ex)
        {
            errorMessage = $"无法加载补丁程序集 {path}：{ex.Message}";
            return false;
        }

        // 获取补丁版本
        int patchVersion = GetVersionFromAssembly(asm, out string? versionError);
        if (versionError != null)
        {
            loadContext.Unload();
            errorMessage = versionError;
            return false;
        }

        // 版本必须递增
        if (patchVersion <= _currentVersion)
        {
            loadContext.Unload();
            errorMessage = $"补丁版本过低，当前版本：{_currentVersion}，补丁版本：{patchVersion}";
            return false;
        }

        // 应用补丁
        try
        {
            _harmony.PatchAll(asm);
        }
        catch (Exception ex)
        {
            loadContext.Unload();
            errorMessage = $"应用补丁失败：{ex.Message}";
            return false;
        }

        // 记录新上下文和版本
        _currentLoadContext = loadContext;
        _currentVersion = patchVersion;
        return true;
    }
    /// <summary>
    /// 从程序集中获取实现了 IVersioned 接口的类的版本号
    /// </summary>
    private static int GetVersionFromAssembly(Assembly asm, out string? error)
    {
        error = null;
        try
        {
            // 查找所有实现了 IVersioned 接口的非抽象类
            var versionedType = asm.GetTypes()
                .FirstOrDefault(t => typeof(IVersioned).IsAssignableFrom(t) && !t.IsInterface && !t.IsAbstract);

            if (versionedType == null)
            {
                error = $"程序集 {asm.GetName().Name} 中未找到实现 IVersioned 接口的类型";
                return 0;
            }

            // 实例化并获取版本号
            var obj = Activator.CreateInstance(versionedType);
            var instance = obj as IVersioned;
            return instance!.Version;
        }
        catch (Exception ex)
        {
            error = $"获取版本号失败：{ex.Message}";
            return 0;
        }
    }

    private static string GetHotfixPath(string file)
    {
        string fullPath = Path.GetFullPath(file);
        string fullPath2 = Path.GetFullPath("d");
        return $"{fullPath}.dll";
    }

    /// <summary>
    /// 回滚所有补丁并卸载程序集上下文
    /// </summary>
    public void RevertAll()
    {
        _harmony.UnpatchAll(_harmony.Id);
        UnloadCurrentContext();
        _currentVersion = 0;
    }

    private void UnloadCurrentContext()
    {
        if (_currentLoadContext != null)
        {
            _currentLoadContext.Unload();
            _currentLoadContext = null;
        }
    }

}