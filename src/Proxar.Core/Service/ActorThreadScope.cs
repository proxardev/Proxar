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


using Proxar.ActorSingletonCore.Interfaces;
using Proxar.AppHost;
using Proxar.AppHost.Interfaces;
using Proxar.ServiceCore.Rpc;
using Proxar.ServiceSynchronizationContext;
using Proxar.Time;

namespace Proxar.ServiceCore;


internal static class ActorThreadScope
{


    [ThreadStatic]
    public static List<IActorSingleton?> ActorSingletonList = null!;

    [ThreadStatic]
    public static long expireAt = 0;
    public static long ExpireAt
    {
        get
        {
            if (expireAt == 0)
            {
                expireAt = FrameTimeHelper.GetSeconds() + CacheLiveTime;
            }
            return expireAt;
        }
    }

    [ThreadStatic]
    public static ServiceBase Service = null!;

    [ThreadStatic]
    private static IServiceGroup serviceGroup = null!;

    [ThreadStatic]
    internal static long SecondsCache;
    [ThreadStatic]
    internal static long MilliSecondsTimeCache;

    [ThreadStatic]
    public static int Version;
    [ThreadStatic]
    internal static string? RpcServiceName;
    [ThreadStatic]
    internal static string? RpcMethodName;
    [ThreadStatic]
    internal static long SpecialRpcTimeout;
    internal static long RpcTimeout
    {
        get
        {
            var value = SpecialRpcTimeout;
            if (value != 0)
            {
                return value;
            }
            return RpcConfig.GlobalRpcTimeoutSeconds;
        }
    }


    public static IServiceGroup ServiceGroup => serviceGroup ?? GetDefaultServiceGroup();

    private static IServiceGroup GetDefaultServiceGroup()
    {
        return AppHostBuilder.Instance.DefaultServiceGroup;
    }

    internal static IServiceGroup ThreadServiceGroup
    {
        set
        {
            serviceGroup = value;
        }
    }


    [ThreadStatic]
    public static long OperateServiceId = 0;


    public const int CacheLiveTime = 60 * 5;
    public const int CheckReleaseMilliTime = 1000 * 60 * 5;


    public static void BindActor()
    {
        var actorSynchronizationContext = SynchronizationContextHelper
            .GetSynchronization<ActorSynchronizationContext>()!;
        ActorSingletonList = actorSynchronizationContext.ActorSingletons;
        Service = actorSynchronizationContext.GetService();
        OperateServiceId = Service.GetServiceId();
        serviceGroup = Service.ServiceGroup;
    }

    public static void UnbindActor()
    {
        ActorSingletonList = null!;
        Service = null!;
        OperateServiceId = 0;
    }

    public static void OnBeginTask()
    {
        expireAt = 0;
        SecondsCache = 0;
        MilliSecondsTimeCache = 0;
    }

}