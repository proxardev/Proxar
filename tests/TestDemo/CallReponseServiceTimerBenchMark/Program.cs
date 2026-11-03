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
using Proxar.ServiceCore;

namespace Test;

internal class Program
{
    public static void Main(string[] args)
    {
        AppHostBuilder.Instance
            .SetCommandLineArgs(args)
            .ConfigureDefaultServiceGroup(hostCluster =>
            {
                hostCluster.AddServiceGroupStartAction(async serviceId =>
                {
                    var collectServiceId = Service.CreateService<CollectService>();
                    Service.GetServiceProxy<CollectServiceProxy>(collectServiceId).Loop();


                    var serviceIds = new List<long>();
                    for (int i = 0; i < 10000; i++)
                    {
                        var testServiceId = Service.CreateService<TestService>();
                        serviceIds.Add(testServiceId);
                    }
                    foreach (var testServiceId in serviceIds)
                    {
                        var proxy = Service.GetServiceProxy<TestServiceProxy>(testServiceId);
                        proxy.SetCollectServiceId(collectServiceId);
                        proxy.LoopCallRpc(serviceIds);
                    }
                });
            })
            .Build();
    }

}
