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
using Proxar.AppHost;
using Proxar.IdGenerator.SnowflakeId;
using Proxar.ServiceCore;
using Proxar.ServiceCore.CustomException;
using Proxar.ServiceCore.Router;
using Proxar.ServiceCore.Rpc;
using Proxar.Tasks;

namespace ServiceIntegrationTesting;

public class TestRpcData
{
#pragma warning disable CS0169
    int Test;
#pragma warning restore CS0169
}

public partial class TestServiceRpcException : ServiceBase
{
    private long targetServiceId = 0;
    private long notExistServiceId = 0;
    private bool notExistServiceIdClosed = false;

    private async ZFTask TryCloseNotExistService()
    {
        if (notExistServiceIdClosed)
        {
            return;
        }
        var baseProxy = Service.GetServiceProxy<ServiceBaseProxy>(this.notExistServiceId);
        await baseProxy.ExecuteServiceClose();
        notExistServiceIdClosed = true;
    }

    [ServiceMethod]
    private void SetTargetTestService(long serviceId)
    {
        targetServiceId = serviceId;
    }

    [ServiceMethod]
    private void SetNotExistTargetTestService(long serviceId)
    {
        notExistServiceId = serviceId;
    }

    private async ZFTask HandleResult<T>(ZFTask<T> task, int isThrow, RpcCode code)
    {
        if (isThrow == 1)
        {
            try
            {
                await task;
                TestResultHelper.SetFinishTest(new Exception("rpc except exception，but not"));
            }
            catch (ProxarServiceRpcException e)
            {
                e.Code.Should().Be(code);
            }
            catch (Exception)
            {
                code.Should().Be(RpcCode.CommonFail);
            }
        }
        else
        {
            var result = await task.AsRpcResult();
            result.Exception.Should().NotBeNull();
            result.Code.Should().Be(code);
        }
        TestResultHelper.SetFinishTest();
    }

    [ServiceMethod]
    private async ZFTask Rpc_TargetServiceNodeIsZero_Throw(int isThrow)
    {
        Exception? ex = null;
        try
        {
            var task = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(0).ExecuteThrow();
        }
        catch (Exception e)
        {
            ex = e;
        }
        ex.Should().NotBeNull();
        TestResultHelper.SetFinishTest();
    }

    [ServiceMethod]
    private async ZFTask Rpc_TargetServiceNodeNotFound_Throw(int isThrow)
    {
        var generator = new SnowflakeIdGenerator(ProxarHost.Instance.AppOptions.WorkerId + 10, ServiceConfig.SnowflakeInfo);
        var generateServiceId = generator.NewId();
        await TryCloseNotExistService();
        var code = RpcCode.WorkerNodeNotFound;
        var task = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(generateServiceId).ExecuteThrow();
        await this.HandleResult(task, isThrow, code);
    }

    [ServiceMethod]
    private async ZFTask Rpc_TargetServiceNotFound_Throw(int isThrow)
    {
        await TryCloseNotExistService();
        var code = ServiceRouterHelper.IsLocalService(this.notExistServiceId) ? RpcCode.LocalServiceNotFound : RpcCode.ServiceNotFound;
        if (code == RpcCode.LocalServiceNotFound)
        {
            Exception? ex = null;
            try
            {
                var task = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(this.notExistServiceId).ExecuteThrow();
            }
            catch (Exception e)
            {
                ex = e;
            }
            ex.Should().NotBeNull();
            TestResultHelper.SetFinishTest();
        }
        else
        {
            var task = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(this.notExistServiceId).ExecuteThrow();
            await this.HandleResult(task, isThrow, code);

        }
    }

    [ServiceMethod]
    private async ZFTask Rpc_SendThrowException_Throw(int isThrow)
    {
        Exception? ex = null;
        try
        {
            var task = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(this.targetServiceId).ReceiveObject(new TestRpcData());
        }
        catch (Exception e)
        {
            ex = e;
        }
        ex.Should().NotBeNull();
        TestResultHelper.SetFinishTest();
    }

    [ServiceMethod]
    private async ZFTask Rpc_TargetExceuteTimeout_Throw(int isThrow)
    {
        await TryCloseNotExistService();
        var code = RpcCode.Timeout;
        ZFTask<int>? task = null;
        var seconds = 9;
        using (var rpcArgs = new RpcArgs())
        {
            rpcArgs.SetTimeout(seconds);
            task = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(this.targetServiceId).ExecuteTimoutReturn(seconds * 6 + 1);
        }
        await this.HandleResult(task, isThrow, code);
    }

    [ServiceMethod]
    private async ZFTask Rpc_TargetMulExceuteTimeout_Throw(int isThrow)
    {
        await TryCloseNotExistService();
        var code = RpcCode.Timeout;
        var tasks = new List<ZFTask<int>>();
        var secondsList = new List<int>()
        {
            10,20,30
        };
        foreach (var seconds in secondsList)
        {
            using (var rpcArgs = new RpcArgs())
            {
                rpcArgs.SetTimeout(seconds);
                var task = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(this.targetServiceId).ExecuteTimoutReturn(60);
                tasks.Add(task);
            }
        }
        foreach (var task in tasks)
        {
            await this.HandleResult(task, isThrow, code);
        }
    }


    [ServiceMethod]
    private async ZFTask Rpc_TargetExceuteException_Throw(int isThrow)
    {
        var task = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(this.targetServiceId).ExecuteThrow();
        await this.HandleResult(task, isThrow, RpcCode.CommonFail);
    }


    [ServiceMethod]
    private async ZFTask Rpc_MissingProtoMethod_Throw(int isThrow)
    {
        var proxy = Service.GetServiceProxy<TestServiceRpcException_ReceiveProxy>(this.targetServiceId);
        proxy.SetOnceErrorAction();

        var task = Service.GetServiceProxy<TestServiceRpcExceptionProxy>(this.targetServiceId).NotMethodTest();
        await this.HandleResult(task, isThrow, RpcCode.NotFoundProto);
    }

    [ServiceMethod]
    private int NotMethodTest()
    {
        return 0;
    }
}
