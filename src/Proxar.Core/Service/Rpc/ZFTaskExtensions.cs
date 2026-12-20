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


using Proxar.ServiceCore.CustomException;
using Proxar.ServiceCore.Rpc;
using Proxar.Tasks;
namespace Proxar.ServiceCore;



public static partial class ZFTaskExtensions
{

    /// <summary>
    /// 等待任务并把结果转为 <see cref="RpcResult{T}"/>，不抛异常。
    /// </summary>
    /// <remarks>
    /// 只捕获任务内部的异常；调用发起阶段同步抛出的异常仍需自行 try-catch。
    /// 使用返回值时，应先判断 <see cref="RpcResult{T}.Code"/> 是否有异常。
    /// </remarks>
    /// <remarks>
    /// </remarks>
    /// <typeparam name="T">任务返回值类型。</typeparam>
    /// <param name="self">要等待的任务。</param>
    /// <returns><see cref="RpcResult{T}"/></returns>
    public static async ZFTask<RpcResult<T>> AsRpcResult<T>(this ZFTask<T> self)
    {
        try
        {
            var result = await self;
            return new RpcResult<T>(result);
        }
        catch (ProxarServiceRpcException e)
        {
            return new RpcResult<T>(e);
        }
        catch (Exception e)
        {
            return new RpcResult<T>(RpcCode.CommonFail, e);
        }
    }
}