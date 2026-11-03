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
using Proxar.ServiceCore.Interfaces;
using TestShared.TestClass;
namespace ServiceIntegrationTesting.TestClass;

public abstract class TestClass_ServiceRpcException<TService, T> : TestClassBase
    where TService : ServiceBase
     where T : class, IServiceProxyBase
{
    [Theory]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetServiceNodeIsZero_Throw), 0)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetServiceNodeIsZero_Throw), 1)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetServiceNotFound_Throw), 0)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetServiceNotFound_Throw), 1)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_SendThrowException_Throw), 0)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_SendThrowException_Throw), 1)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetExceuteTimeout_Throw), 0)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetExceuteTimeout_Throw), 1)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetMulExceuteTimeout_Throw), 0)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetMulExceuteTimeout_Throw), 1)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetExceuteException_Throw), 0)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_TargetExceuteException_Throw), 1)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_MissingProtoMethod_Throw), 0)]
    [InlineData(nameof(TestServiceRpcExceptionProxyClass.Rpc_MissingProtoMethod_Throw), 1)]
    internal async Task CallMethodTest(string methodName, int args = int.MinValue, int args2 = int.MinValue,
        int args3 = int.MinValue,
        int args4 = int.MinValue
        )
    {
        await this.CallMethod<TestServiceRpcException>(methodName, args, args2, args3, args4);
    }
}
