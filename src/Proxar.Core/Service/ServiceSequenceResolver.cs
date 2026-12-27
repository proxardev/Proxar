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
using System.Collections.Concurrent;
using System.ComponentModel;

namespace Proxar.ServiceCore;

/// <summary>
/// 知名服务序列号解析器。知名服务框架和业务各自维护独立的配置文件，
/// 启动时一次性加载到字典中
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
[ExcludeFromDoc]
public class ServiceSequenceResolver : Singleton<ServiceSequenceResolver>
{
    private readonly ConcurrentDictionary<string, int> _serviceSequences = new();
    private readonly ConcurrentDictionary<int, string> sequences2Services = new();

    /// <summary>
    /// Registers the specified sequence identifier.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="sequenceId">The sequence identifier.</param>
    /// <exception cref="Exception"></exception>
    public void Register<T>(int sequenceId) where T : ServiceBase, IKnownService
    {
        var name = typeof(T).FullName!;
        if (_serviceSequences.ContainsKey(name))
        {
            throw new Exception($"{name} unique service register repeat, now sequenceId {sequenceId}, old:{_serviceSequences[name]}");
        }
        if (sequences2Services.ContainsKey(sequenceId))
        {
            throw new Exception($"{sequenceId} unique service id register repeat, now sequenceId {name}, old:{sequences2Services[sequenceId]}");
        }
        _serviceSequences[name] = sequenceId;
        sequences2Services[sequenceId] = name;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ServiceSequenceResolver"/> class.
    /// </summary>
    public ServiceSequenceResolver()
    {
    }

    /// <summary>
    /// 根据服务名查找对应的序列号。业务配置优先，框架配置兜底。
    /// </summary>
    /// <param name="serviceName">服务名称，如 "Gateway"、"ChatService"</param>
    /// <returns>序列号，如果未找到则返回 null</returns>
    internal int? ResolveSequence(string serviceName)
    {
        if (_serviceSequences.TryGetValue(serviceName, out var sequence))
            return sequence;
        return null;
    }

    /// <summary>
    /// 判断指定名称的服务是否为知名服务
    /// </summary>
    internal bool IsKnownService(string serviceName)
    {
        return _serviceSequences.ContainsKey(serviceName);
    }
}