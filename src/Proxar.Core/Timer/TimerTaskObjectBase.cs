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


using Proxar.ServiceSynchronizationContext;
using Proxar.Timer.Interfaces;

namespace Proxar.Timer;

internal abstract class TimerTaskObjectBase : BaseObject, IProxarTimerTask, ISyncContextSchedule
{
    public long TimerId;
    protected long id;
    protected Action<long>? onBeforeInvoke;
    protected bool cancel = false;
    protected bool clearInfo = true;

    public TimerTaskObjectBase Init(long id, Action<long>? onInvoke, bool runClearInfo = true)
    {
        this.id = id;
        this.onBeforeInvoke = onInvoke;
        this.clearInfo = runClearInfo;
        BindSynchronizationContext();
        return this;
    }

    public TimerTaskObjectBase() : base()
    {

    }

    public void SetTimerId(long id)
    {
        Interlocked.Exchange(ref TimerId, id);
    }

    protected void Reset()
    {
        this.SetTimerId(0);
        TimerId = 0;
        this.id = 0;
        this.cancel = false;
        this.clearInfo = false;
        this.onBeforeInvoke = null;
    }

    public void Run(long id)
    {
        var synchronizationContext = this.GetSynchronization();
        if (synchronizationContext == null)
        {
            return;
        }
        synchronizationContext.Post(this);
    }

    protected abstract void RunCore();

    public void Cancel()
    {
        this.cancel = true;
        this.onBeforeInvoke = null;
        this.OnCancel();
    }

    protected virtual void OnCancel()
    {

    }

    public bool IsCancel()
    {
        return this.cancel;
    }

    public void RunAction()
    {
        this.RunCore();
    }
}