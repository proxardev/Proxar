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


using Proxar.AppHost;
using Proxar.Network.Interfaces;
using System.Text.Json;

namespace Proxar.Network;

using ClusterConfigType = Dictionary<long, Dictionary<string, string>>;


/// <summary>
/// 默认的ip、端口解析器
/// </summary>
/// <remarks>
/// 默认从集群配置文件读取工作节点的 IP 和端口。
/// </remarks>
public class DefaultEndpointResolver : IEndpointResolver
{



    private static ClusterConfigType ClusterConfigInfos = null!;

    /// <summary>
    /// 根据工作节点 ID 解析 IP 和端口。
    /// </summary>
    /// <param name="workerId">工作节点 ID。</param>
    /// <returns>IP 和端口。</returns>
    public delegate (string Ip, int Port) IpPortResolver(long workerId);

    /// <summary>
    /// 获取 IP 端口解析委托，默认使用 <see cref="GetIpPortDefault"/>。
    /// </summary>
    public static IpPortResolver GetIpPort { get; private set; } = GetIpPortDefault;

    /// <summary>
    /// 从集群配置文件读取指定工作节点的 IP 和端口。
    /// </summary>
    /// <param name="workerId">工作节点 ID。</param>
    /// <returns>IP 和端口。</returns>
    public static (string Ip, int Port) GetIpPortDefault(long workerId)
    {
        TryLoadClusterConfig(out var clusterConfigs);
        var infos = clusterConfigs[workerId];

        return (infos["Ip"], int.Parse(infos["Port"]));
    }

    private static bool TryLoadClusterConfig(out ClusterConfigType keyValuePairs)
    {
        if (ClusterConfigInfos != null)
        {
            keyValuePairs = ClusterConfigInfos;
            return true;
        }
        string filePath = Path.Combine(Environment.CurrentDirectory, ProxarHost.Instance.AppOptions.ClusterConfigFile);
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"文件不存在: {filePath}");

        string jsonContent = File.ReadAllText(filePath);
        var dict = JsonSerializer.Deserialize<ClusterConfigType>(jsonContent)
                   ?? throw new InvalidOperationException("JSON 根对象不是有效的字典");
        keyValuePairs = dict;
        ClusterConfigInfos = dict;
        return true;
    }

    /// <summary>
    /// 根据工作节点 ID 解析 IP 和端口。
    /// </summary>
    /// <param name="workerId">工作节点 ID。</param>
    /// <returns>IP 和端口。</returns>
    public (string Ip, int Port) Resolve(long workerId)
    {
        return GetIpPortDefault(workerId);
    }
}