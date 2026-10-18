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
using Proxar.Timer.Extensions;

namespace Proxar.Timer;

internal class TimerTaskObject : TimerTaskObjectBase, IResettable, IPoolable2
{
    protected Action? action;

    private static readonly ObjectPool<TimerTaskObject> Pool = PoolProvider.Instance.Create<TimerTaskObject>();
    internal static TimerTaskObject Rent()
    {
        return Pool.Get();
    }

    public bool TryReset()
    {
        this.Reset();
        return true;
    }

    public void ReturnToPool()
    {
        Pool.Return(this);
    }

    public TimerTaskObject Init(long id, Action action, Action<long>? onInvoke, bool runClearInfo = true)
    {
        this.action = action;
        base.Init(id, onInvoke, runClearInfo);
        return this;
    }

    protected override void Run2()
    {
        var action = this.action;
        var onBeforeInvoke = this.onBeforeInvoke;
        if (this.clearInfo)
        {
            this.action = null;
            this.onBeforeInvoke = null;
        }

        if (cancel)
        {
            this.CheckReturnOrDispose();
            return;
        }
        var id = this.id;
        onBeforeInvoke?.Invoke(id);
        action?.Invoke();

    }

    protected override void OnCancel()
    {
        this.action = null;
    }
}
