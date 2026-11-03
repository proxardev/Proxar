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


using Proxar.ServiceCore.Interfaces;
using Proxar.ServiceCore.Rpc;

namespace Proxar.ServiceCore.CustomException;

public class LocalServiceNotFoundException : ProxarServiceRpcException
{

    public long FromServiceId { get; }
    public long ToServiceId { get; }
    public long RpcId { get; }
    public LocalServiceNotFoundException(string message) : base(message) { }
    public LocalServiceNotFoundException(long toService, long proxyId, IServiceMessage serviceMessage) :
        base($"rpc from {serviceMessage.GetFromServiceId()} to {toService}, proxyId {proxyId}, local service not found. ")
    {
        this.FromServiceId = serviceMessage.GetFromServiceId();
        this.ToServiceId = toService;
        this.RpcId = serviceMessage.GetSeq();
    }

    public override RpcCode Code => RpcCode.LocalServiceNotFound;
}
