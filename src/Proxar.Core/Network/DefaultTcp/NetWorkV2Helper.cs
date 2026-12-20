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
using Proxar.Tasks;
namespace Proxar.Network;


/// <summary>
/// 按应用配置启动内部或外部网络 TCP 监听。
/// </summary>
public static class NetWorkV2Helper
{
    /// <summary>
    /// 启动内部网络 TCP 监听；IP 为空或端口为 0 时不启动。
    /// </summary>
    /// <returns>启动任务。</returns>
    public static async ZFTask ConfigureInternalNet()
    {
        var ip = ProxarHost.Instance.AppOptions.Ip;
        var port = ProxarHost.Instance.AppOptions.Port;
        if (ip.Count() != 0 && port != 0)
        {
            await TcpSocketManager.Instance.InitializeInternalNetworkSocketService(ip, port);
        }
    }

    /// <summary>
    /// 启动外部网络 TCP 监听，用于客户端接入；IP 为空或端口为 0 时不启动。
    /// </summary>
    /// <param name="onClientChannelConnectedCallback">连接建立时的回调，可为 null。</param>
    /// <returns>启动任务。</returns>
    public static async ZFTask ConfigureExternalNet(OnChannelConnectedCallback? onClientChannelConnectedCallback)
    {
        var clientIp = ProxarHost.Instance.AppOptions.ClientIp;
        var clientPort = ProxarHost.Instance.AppOptions.ClientPort;
        if (clientIp.Count() != 0 && clientPort != 0)
        {
            await TcpSocketManager.Instance.InitializeExternalNetworkSocketService(clientIp, clientPort, onClientChannelConnectedCallback);
        }
    }
}