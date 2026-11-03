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
using Proxar.ServiceCore.CustomException;
using Proxar.ServiceCore.Interfaces;

namespace Proxar.ServiceCore.Router;


internal class ServiceInternalRouter : IInternalMessageInvoker
{

    public void SendRaw(long ProxyId, long serviceId, IServiceMessage serviceMessage)
    {
        var service = ServiceManager.Instance.GetService(serviceId);
        if (service == null)
        {
            throw new LocalServiceNotFoundException(serviceId, ProxyId, serviceMessage);
        }
        service.PushMessage(serviceMessage);
    }

    public void PushQueue0MessageRaw(long ProxyId, long serviceId, IServiceMessage serviceMessage)
    {
        var service = ServiceManager.Instance.GetService(serviceId);
        if (service == null)
        {
            throw new LocalServiceNotFoundException(serviceId, ProxyId, serviceMessage);
        }
        service.PushQueue0Message(serviceMessage);
    }

    public void PushQueue0Message(long ProxyId, long serviceId, IServiceMessage serviceMessage)
    {
        var workerId = ServiceRouterHelper.GetWorkerId(serviceId);
        if (workerId == ProxarHost.Instance.AppOptions.WorkerId)
        {
            var service = ServiceManager.Instance.GetService(serviceId);
            if (service == null)
            {
                throw new LocalServiceNotFoundException(serviceId, ProxyId, serviceMessage);
            }
            service.PushQueue0Message(serviceMessage);
        }
        ServiceRouterHelper.SendNet(serviceId, serviceMessage);
    }



}