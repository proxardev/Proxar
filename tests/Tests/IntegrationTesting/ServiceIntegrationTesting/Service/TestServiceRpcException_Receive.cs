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
using Proxar.ServiceSynchronizationContext;
using Proxar.Tasks;
using Proxar.Timer;

namespace ServiceIntegrationTesting;

public partial class TestServiceRpcException_Receive : ServiceBase
{

    [ServiceMethod]
    private int ExecuteThrow()
    {
        SetOnceErrorAction();
        throw new Exception("ExecuteThrow");
    }

    [ServiceMethod]
    private async ZFTask<int> ExecuteTimoutReturn(int seconds)
    {
        await TimerActorSingleton.Current.Delay(1000 * seconds);
        return 0;
    }

    [ServiceMethod]
    private int ReceiveObject(TestRpcData testRpcData)
    {
        return 0;
    }

    [ServiceMethod]
    private void SetOnceErrorAction()
    {
        var actorSynchronizationContext = SynchronizationContextHelper.GetSynchronization<ActorSynchronizationContext>();
        actorSynchronizationContext!.ErrorAction = OnceErrorAction;
    }
    private void OnceErrorAction(Exception ex, string msg)
    {
        var actorSynchronizationContext = SynchronizationContextHelper.GetSynchronization<ActorSynchronizationContext>();
        actorSynchronizationContext!.ErrorAction = null;
    }
}
