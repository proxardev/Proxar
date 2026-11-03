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


using Proxar.Logging;
using Proxar.Network.Interfaces;
using Proxar.ServiceCore;
using Proxar.ServiceCore.Interfaces;
using Proxar.Tasks;
namespace Proxar.Network;


[KnownService(3)]
internal partial class ClusterBus : ServiceBase, IKnownService
{
    private Dictionary<long, IChannel> channels = new Dictionary<long, IChannel>();
    private Dictionary<long, List<ZFTask>> waitCreate = new Dictionary<long, List<ZFTask>>();

    private ZFTask TryGetOrCreateChannel(long workerId)
    {
        if (channels.ContainsKey(workerId))
        {
            return ZFTask.CompletedTask;
        }
        var create = !waitCreate.ContainsKey(workerId);
        var task = new ZFTask();
        if (create)
        {
            waitCreate[workerId] = new List<ZFTask>();
        }
        waitCreate[workerId].Add(task);
        if (create)
        {
            TryConnect(workerId).Coroutine();
        }
        return task;
    }

    private async ZFTask TryConnect(long workerId)
    {
        try
        {
            var (ip, port) = ChannelConfig.EndpointResolver.Resolve(workerId);
            var channel = await ChannelConfig.ChannelFactory.CreateChannel(ip, port);
            channels[workerId] = channel;
        }
        catch (Exception e)
        {
            if (waitCreate.Remove(workerId, out var tasks2))
            {
                foreach (var task in tasks2)
                {
                    try
                    {
                        task.SetException(e);
                    }
                    catch (Exception)
                    {
                    }
                }
            }
            ProxarLogger.Error(e);
            return;
        }
        if (waitCreate.Remove(workerId, out var tasks))
        {
            foreach (var task in tasks)
            {
                task.SetResult();
            }
        }
    }

    [ServiceMethod(1)]
    [ServiceMethodAction(true, true)]
    private async ZFTask Send(long workerId, IServiceMessage message)
    {
        try
        {
            var netMessage = (INetMessage)message;
            await TryGetOrCreateChannel(workerId);
            var channel = channels[workerId];
            channel.Send(netMessage);
        }
        catch (Exception e)
        {
            Service.TryResponseException(message.GetFromServiceId(), message.GetSeq(), message, e);
            throw;
        }
    }

}