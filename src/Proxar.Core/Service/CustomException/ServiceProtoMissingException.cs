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

public class ServiceProtoMissingException : ProxarServiceRpcException
{
    public string? ServiceName { get; }
    public long ServiceId { get; }
    public long FromServiceId { get; }
    public int Proto { get; }

    public override RpcCode Code => RpcCode.NotFoundProto;

    public ServiceProtoMissingException(string message) : base(message)
    {

    }

    public ServiceProtoMissingException(string serviceName, long nowServiceId, long fromServiceId, int proto)
        : base($"Service '{serviceName}({nowServiceId})' missing proto '{proto}', from '{fromServiceId}'.")
    {
        this.ServiceName = serviceName;
        this.ServiceId = nowServiceId;
        this.FromServiceId = fromServiceId;
        this.Proto = proto;
    }
}
