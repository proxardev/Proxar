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


using FluentAssertions;
using Proxar.ServiceCore;
using Proxar.Tasks;
using System.Diagnostics.CodeAnalysis;

namespace ServiceIntegrationTesting;

public partial class TestService_RawMessage : ServiceBase
{

    [AllowNull]
    private ITestService_RawMessage_Receive proxy;

    [ServiceMethod]
    [ServiceMethodAction(true)]
    private void SetTargetProxy(ITestService_RawMessage_Receive proxy)
    {
        this.proxy = proxy;
    }

    private ITestService_RawMessage_Receive GetTargetServiceProxy()
    {
        return this.proxy;
    }

    [ServiceMethod]
    private async ZFTask PlayerScore_Raw_SendReceiveSucc()
    {
        var input = new PlayerScore { PlayerId = 42, Score = 100 };

        var result = 0;
        var proxy = this.GetTargetServiceProxy();
        switch (proxy)
        {
            case TestService_RawMessage_ReceiveProxy testService_RawMessage_ReceiveProxy:

                result = await testService_RawMessage_ReceiveProxy.Raw.RawPlayerScoreArgsReceive(input);
                break;
            case TestService_RawMessage_ReceiveProxyClass testService_RawMessage_ReceiveProxyClass:

                result = await testService_RawMessage_ReceiveProxyClass.Raw.RawPlayerScoreArgsReceive(input);
                break;
            default:
                break;
        }

        result.Should().Be(input.TotalScore());
        TestResultHelper.SetFinishTest();
    }

    [ServiceMethod]
    private async ZFTask PlayerScore_Queue0_SendReceiveSucc()
    {
        var input = new PlayerScore { PlayerId = 42, Score = 100 };
        var result = 0;
        var proxy = this.GetTargetServiceProxy();
        switch (proxy)
        {
            case TestService_RawMessage_ReceiveProxy testService_RawMessage_ReceiveProxy:

                result = await testService_RawMessage_ReceiveProxy.Raw.RawPlayerScoreArgsReceive(input);
                break;
            case TestService_RawMessage_ReceiveProxyClass testService_RawMessage_ReceiveProxyClass:

                result = await testService_RawMessage_ReceiveProxyClass.Raw.RawPlayerScoreArgsReceive(input);
                break;
            default:
                break;
        }
        result.Should().Be(input.TotalScore());
        TestResultHelper.SetFinishTest();
    }

    [ServiceMethod]
    private async ZFTask PlayerScore_RawQueue0_SendReceiveSucc()
    {
        var input = new PlayerScore { PlayerId = 42, Score = 100 };
        var result = 0;
        var proxy = this.GetTargetServiceProxy();
        switch (proxy)
        {
            case TestService_RawMessage_ReceiveProxy testService_RawMessage_ReceiveProxy:

                result = await testService_RawMessage_ReceiveProxy.Raw.RawPlayerScoreArgsReceive(input);
                break;
            case TestService_RawMessage_ReceiveProxyClass testService_RawMessage_ReceiveProxyClass:

                result = await testService_RawMessage_ReceiveProxyClass.Raw.RawPlayerScoreArgsReceive(input);
                break;
            default:
                break;
        }
        result.Should().Be(input.TotalScore());
        TestResultHelper.SetFinishTest();
    }

}