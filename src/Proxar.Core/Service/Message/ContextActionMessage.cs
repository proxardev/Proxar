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


using Microsoft.Extensions.ObjectPool;
using Proxar.CachePool;
using Proxar.CachePool.Interfaces;
using Proxar.ServiceSynchronizationContext;

namespace Proxar.ServiceCore.Message;


internal class ContextActionMessage : NativeServiceMessage, IPoolable2, IResettable
{
    private object? state;
    private SendOrPostCallback? sendOrPostCallback1;
    private Action? action;
    private ISyncContextSchedule? schedule;


    internal static ObjectPool<ContextActionMessage>? ContextActionMessagePool { get; set; } = PoolProvider.Instance.Create<ContextActionMessage>();

    public ContextActionMessage()
    {
        this.action = null;
        this.schedule = null!;

    }

    public ContextActionMessage Set(SendOrPostCallback sendOrPostCallback, object? state)
    {
        this.sendOrPostCallback1 = sendOrPostCallback;
        this.state = state;
        this.action = null;
        this.schedule = null!;
        return this;
    }

    public ContextActionMessage Set(Action action)
    {
        this.schedule = null!;
        this.action = action;
        return this;
    }

    public ContextActionMessage Set(ISyncContextSchedule schedule)
    {
        this.action = null;
        this.schedule = schedule;
        return this;
    }

    public void Init()
    {
        this.SetHeadData(0, 0, 0, ProtoBase.ContextAction);
    }

    public void Execute()
    {
        this.action?.Invoke();
        this.sendOrPostCallback1?.Invoke(this.state);
        this.schedule?.RunAction();
    }

    public void ReturnToPool()
    {
        if (ContextActionMessagePool != null)
        {
            ContextActionMessagePool.Return(this);
        }
    }

    public static ContextActionMessage Rent()
    {
        if (ContextActionMessagePool != null)
        {
            return ContextActionMessagePool.Get();
        }
        return new ContextActionMessage();
    }

    bool IResettable.TryReset()
    {
        this.state = null;
        this.schedule = null;
        this.sendOrPostCallback1 = null;
        this.action = null;
        return true;
    }
}