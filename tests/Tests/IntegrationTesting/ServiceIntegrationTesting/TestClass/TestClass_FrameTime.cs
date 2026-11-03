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



using TestShared.TestClass;
namespace ServiceIntegrationTesting.TestClass;

public class TestClass_FrameTime : TestClassBase
{

    [Theory]
    [InlineData(nameof(TestService_FrameTimeProxyClass.FirstCall_SetsCacheAndReturnsNonZero))]
    [InlineData(nameof(TestService_FrameTimeProxyClass.SyncBlock_SameMilliSeconds))]
    [InlineData(nameof(TestService_FrameTimeProxyClass.SyncBlock_SameSeconds))]
    [InlineData(nameof(TestService_FrameTimeProxyClass.MilliSecondConsistency_BothOrders))]
    [InlineData(nameof(TestService_FrameTimeProxyClass.CacheNotReset_TimeDoesNotChange))]
    [InlineData(nameof(TestService_FrameTimeProxyClass.AfterAsync_TimeRefreshes), 3)]
    internal async Task CallTargetProtoMethod(string methodName, int args = int.MinValue, int args2 = int.MinValue,
        int args3 = int.MinValue,
        int args4 = int.MinValue
        )
    {
        await this.CallMethodByProxy<TestService_FrameTime, TestService_FrameTimeProxyClass>(methodName, args, args2, args3, args4);
    }
}
