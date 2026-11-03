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


using Proxar.ServiceCore.Rpc;

namespace Proxar.ServiceCore.CustomException;

internal static class RpcExceptionFactory
{
    private static readonly Dictionary<RpcCode, Func<string, ProxarServiceRpcException>> _map = new()
    {
        { RpcCode.NotFoundProto,  message => new ServiceProtoMissingException(message) },
        { RpcCode.LocalServiceNotFound,  message => new LocalServiceNotFoundException(message) },
        { RpcCode.ServiceNotFound,  message => new ServiceNotFoundException(message) },
    };

    public static bool TryCreate(RpcCode code, string message, out ProxarServiceRpcException? proxarServiceRpcException)
    {
        if (_map.TryGetValue(code, out var factory))
        {
            proxarServiceRpcException = factory(message);
            return true;
        }
        proxarServiceRpcException = null;
        return false;
    }
}