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
using TestShared.TestClass;

namespace ServiceIntegrationTesting.TestClass;

public abstract class TestClass_RawMessage_Normal<TProxy> : TestClassBase<TestService_RawMessage, TestService_RawMessageProxy>
    where TProxy : ITestService_RawMessage_Receive
{

    [Theory]
    [InlineData(nameof(TestService_RawMessageProxy.PlayerScore_Raw_SendReceiveSucc))]
    [InlineData(nameof(TestService_RawMessageProxy.PlayerScore_Queue0_SendReceiveSucc))]
    [InlineData(nameof(TestService_RawMessageProxy.PlayerScore_RawQueue0_SendReceiveSucc))]
    internal async Task CallMethodTest(string methodName, int args = int.MinValue, int args2 = int.MinValue,
        int args3 = int.MinValue,
        int args4 = int.MinValue
        )
    {
        await this.CallMethodByProxy(methodName, args, args2, args3, args4);
    }

    protected virtual long GetReceiveServiceId()
    {
        var receiveServiceId = Service.CreateService<TestService_RawMessage_Receive>();
        return receiveServiceId;
    }

    protected override void CreateServiceCallBack(long serviceId)
    {
        var proxy = Service.GetServiceProxy<TestService_RawMessageProxy>(serviceId);

        var receiveServiceId = GetReceiveServiceId();
        var receivedProxy = Service.GetServiceProxy<TProxy>(receiveServiceId);

        proxy.Raw.SetTargetProxy(receivedProxy);
    }

}
