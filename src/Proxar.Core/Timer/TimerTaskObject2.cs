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

internal class TimerTaskObject2<T> : TimerTaskObjectBase, IResettable, IPoolable2 where T : class
{
    private T? args;
    private Action<T>? func;

    private static readonly ObjectPool<TimerTaskObject2<T>> Pool = PoolProvider.Instance.Create<TimerTaskObject2<T>>();
    internal static TimerTaskObject2<T> Rent()
    {
        return Pool.Get();
    }

    public TimerTaskObject2<T> Init(long id, T args, Action<T> func, Action<long> onInvoke, bool runClearInfo = true)
    {
        this.func = func;
        this.args = args;
        base.Init(id, onInvoke, runClearInfo);
        return this;
    }

    protected override void Run2()
    {
        var func = this.func;
        var args = this.args!;
        this.func = null;
        this.args = null;

        var onBeforeInvoke = this.onBeforeInvoke;
        if (this.clearInfo)
        {
            this.onBeforeInvoke = null;
        }
        if (cancel)
        {
            this.CheckReturnOrDispose();
            return;
        }
        var id = this.id;
        onBeforeInvoke?.Invoke(id);
        func?.Invoke(args);

    }

    public bool TryReset()
    {
        this.Reset();
        this.func = null;
        this.args = default;
        return true;
    }

    public void ReturnToPool()
    {
        Pool.Return(this);
    }
    protected override void OnCancel()
    {
        this.func = null;
        this.args = null;
    }
}
