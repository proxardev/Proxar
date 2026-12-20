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
using Proxar.Network.Interfaces;
using Proxar.Tasks;
namespace Proxar.Network;


/// <summary>
/// 管理集群内部通信与客户端接入的 TCP 监听。
/// </summary>
public class TcpSocketManager : Singleton<TcpSocketManager>
{
    internal TcpServerListener InternalNetworkTcpServiceManager { get; private set; } = null!;
    internal TcpServerListener ExternalNetworkdTcpServiceManager { get; private set; } = null!;


    /// <summary>
    /// 启动内部网络 TCP 监听，用于服务间通信；连接建立后自动绑定内部通道事件。
    /// </summary>
    /// <param name="ip">监听 IP。</param>
    /// <param name="port">监听端口。</param>
    /// <returns>启动任务。</returns>
    public async ZFTask InitializeInternalNetworkSocketService(string ip, int port)
    {
        InternalNetworkTcpServiceManager = new TcpServerListener();
        InternalNetworkTcpServiceManager.OnConnected = OnInternalClusterChannelConnected;
        await InternalNetworkTcpServiceManager.StartAsync(ip, port);
    }

    private static void OnInternalClusterChannelConnected(IChannel channel)
    {
        TcpChannelHelper.BindInternalChannelEvents(channel);
    }

    /// <summary>
    /// 启动外部网络 TCP 监听，用于客户端接入；连接事件的绑定由传入回调决定。
    /// </summary>
    /// <param name="ip">监听 IP。</param>
    /// <param name="port">监听端口。</param>
    /// <param name="onChannelConnectedCallback">连接建立时的回调，可为 null。</param>
    /// <returns>启动任务。</returns>
    public async ZFTask InitializeExternalNetworkSocketService(string ip, int port, OnChannelConnectedCallback? onChannelConnectedCallback)
    {
        ExternalNetworkdTcpServiceManager = new TcpServerListener();
        ExternalNetworkdTcpServiceManager.OnConnected = onChannelConnectedCallback;
        await ExternalNetworkdTcpServiceManager.StartAsync(ip, port);
    }
}