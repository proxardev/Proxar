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

public class ServiceRpcTimeoutException : ProxarServiceRpcException
{
    public long ServiceId { get; }
    public long RpcId { get; }
    public long ToServiceId { get; }
    public string? ToServiceName { get; }
    public string? ToMethod { get; }
    public long Elapsed { get; }
    public ServiceRpcTimeoutException(string message) : base(message) { }
    public ServiceRpcTimeoutException(long serviceId, long toServiceId, long rpcId, string? serviceName, string? methodName, long elapsed) :
        base($"rpc from {serviceId} to {toServiceId}, rpcId {rpcId}, call {serviceName}-{methodName} timeout, after {elapsed} seconds")
    {
        this.ServiceId = serviceId;
        this.RpcId = rpcId;
        this.ToServiceId = toServiceId;
        this.ToServiceName = serviceName;
        this.ToMethod = methodName;
        this.Elapsed = elapsed;
    }

    public override RpcCode Code => RpcCode.Timeout;
}