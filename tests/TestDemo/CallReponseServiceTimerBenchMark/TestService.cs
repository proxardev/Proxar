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


using Proxar.ServiceCore;
using Proxar.Tasks;
using Proxar.Timer;

namespace Test;

public partial class TestService : ServiceBase
{
    private Action? TestCache = null;
    private long collectServiceId = 0;

    [ServiceMethod]
    private void SetCollectServiceId(long collectServiceId)
    {
        this.collectServiceId = collectServiceId;
    }

    [ServiceMethod]
    public bool Call()
    {
        return true;
    }

    [ServiceMethod]
    public async ZFTask LoopCallTimer()
    {
        var costSize = 200;
        var costs = new List<long>(costSize);
        var sw = new System.Diagnostics.Stopwatch();
        for (; ; )
        {
            try
            {
                sw.Restart();
                await TimerActorSingleton.Current.Delay(10);
            }
            finally
            {
                var elapsedMs = sw.ElapsedMilliseconds;
                sw.Stop();
                costs.Add(elapsedMs);
            }

            if (costs.Count >= costSize)
            {
                Service.GetServiceProxy<CollectServiceProxy>(collectServiceId).AddCost(costs);
                costs.Clear();
            }

        }
    }

    [ServiceMethod]
    public async ZFTask LoopCallRpc(List<long> targetServiceIds)
    {
        this.TestCache = this.Test;
        var timerId = TimerActorSingleton.Current.TimerCall(1, this.TestCache);
        var costSize = 200;
        var costs = new List<long>(costSize);
        var sw = new System.Diagnostics.Stopwatch();
        var candidateCount = targetServiceIds.Count - 1;
        for (; ; )
        {
            await TimerActorSingleton.Current.Delay(1);

            var idx = Random.Shared.Next(0, candidateCount);
            var targetServiceId = targetServiceIds[idx];
            if (targetServiceId == this.GetServiceId())
            {
                idx = targetServiceIds.Count - 1;
                targetServiceId = targetServiceIds[idx];
            }

            try
            {
                sw.Restart();
                await Service.GetServiceProxy<TestServiceProxy>(targetServiceId).Call();
            }
            finally
            {
                sw.Stop();

                var elapsedMs = sw.ElapsedMilliseconds;
                costs.Add(elapsedMs);
            }

            if (costs.Count >= costSize)
            {
                Service.GetServiceProxy<CollectServiceProxy>(collectServiceId).AddCost(costs);
                costs.Clear();
            }

            var timerId2 = TimerActorSingleton.Current.TimerCall(1, this.TestCache);
            TimerActorSingleton.Current.CancelTimer(timerId2);

        }
    }

    public void Test()
    {
        var timerId = TimerActorSingleton.Current.TimerCall(1, this.TestCache!);
    }
}
