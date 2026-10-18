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

internal partial class TestService : ServiceBase
{

    [ServiceMethod]
    public bool Call()
    {
        return true;
    }

    [ServiceMethod]
    public async ZFTask LoopTimerCall(List<long> targetServiceIds)
    {
        var timerId = TimerActorSingleton.Current.TimerCall(1, this.Test);
        for (; ; )
        {
            //Console.WriteLine($"{TimeHelper.TimeStr()}|loop");
            await TimerActorSingleton.Current.Delay(1);

            for (; ; )
            {
                var targetServiceId = targetServiceIds[Random.Shared.Next(0, targetServiceIds.Count - 1)];
                if (targetServiceId == this.GetServiceId())
                {
                    continue;
                }
                await Service.GetServiceProxy<TestServiceProxy>(targetServiceId).Call();
                var timerId2 = TimerActorSingleton.Current.TimerCall(1, this.Test);
                TimerActorSingleton.Current.CancelTimer(timerId2);
                break;
            }

        }
    }

    public void Test()
    {
        var timerId = TimerActorSingleton.Current.TimerCall(1, this.Test);
    }
}
