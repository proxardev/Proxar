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


using HWT;
using Proxar.IdGenerator.Interfaces;
using Proxar.ServiceSynchronizationContext;
using Proxar.Tasks;
using Proxar.Time;
using Proxar.Timer.Extensions;
using Proxar.Timer.Interfaces;
using Proxar.Utilities;
namespace Proxar.Timer;

/// <remarks>
/// 提供基于 <see cref="ITimerObject"/> 的定时器管理基类，支持延迟移除和批量清理。
/// </remarks>
public class TimerBase : BaseObject, ITimerObject
{
    private IIdGenerator<long> timerIdGenerator;
    private Dictionary<long, IProxarTimerTask> timerDict = new Dictionary<long, IProxarTimerTask>();
    private Dictionary<long, IProxarTimerTask> waitCancelTimerDict = new Dictionary<long, IProxarTimerTask>();
    private Dictionary<long, long> timeoutIdMaps = new Dictionary<long, long>();
    private Queue<long> waitRemoveTimerIdQueue = new Queue<long>();
    private bool delayRemoveOnCancel = false;
    private bool registerDelayRemoveAction = false;
    private int delayRemovePerCallRemoveCount = 5;
    private Action<long> RemoveTimerCache;

    /// <summary>
    /// 初始化 <see cref="TimerBase"/> 类的新实例，使用默认配置。
    /// </summary>
    public TimerBase() : base()
    {
        this.timerIdGenerator = GetTimerIdGenerator();
        this.RemoveTimerCache = this.RemoveTimer;
    }

    /// <summary>
    /// 初始化 <see cref="TimerBase"/> 类的新实例，并配置延迟移除策略。
    /// </summary>
    /// <param name="delayRemoveOnCancel">是否在取消定时器时延迟移除（批量清理）。</param>
    /// <param name="delayRemovePerCallRemoveCount">每次调用移除操作时批量清理的最大数量。</param>
    public TimerBase(bool delayRemoveOnCancel,
        int delayRemovePerCallRemoveCount)
        : this()
    {
        this.delayRemovePerCallRemoveCount = Math.Max(this.delayRemovePerCallRemoveCount,
            delayRemovePerCallRemoveCount);
        this.delayRemoveOnCancel = delayRemoveOnCancel;
    }

    private static IIdGenerator<long> GetTimerIdGenerator()
    {
        var synchronizationContext = SynchronizationContextHelper
            .GetSynchronization<ActorSynchronizationContext>()!;
        return synchronizationContext.GetTimerIdGenerator();
    }

    private long TimerCall(long milliSecond, TimerTask timer, bool clearInfo = true)
    {
        Proxar.ServiceCore.Dispatch.DispatchStats.OnTimerRegister(); // [STATS]
        var hashedWheelTimer = TimerManager.Instance.GetHashedWheelTimer();
        return hashedWheelTimer.NewTimeout(timer, TimeSpan.FromMilliseconds(milliSecond));
    }

    private void CancelTimeout(long timeoutId, TimerTask timerTask, Action<long, TimerTask, bool> cancelResultInvoke)
    {
        var hashedWheelTimer = TimerManager.Instance.GetHashedWheelTimer();
        hashedWheelTimer.TryCancel(timeoutId, timerTask, cancelResultInvoke);
    }

    private long TimerCall(long milliSecond, ZFTask task)
    {
        var id = timerIdGenerator.NewId();
        var timer = TimerTaskObject2<ZFTask>.Rent().Init(id, task, FinishTask, this.RemoveTimerCache, true);
        var timeoutId = this.TimerCall(milliSecond, timer);
        this.timerDict[id] = timer;
        this.timeoutIdMaps[id] = timeoutId;
        return id;
    }

    private static void FinishTask(ZFTask task)
    {
        task.SetResult();
    }

    private long TimerCall(long milliSecond, Action action, bool runClearInfo, bool removeTimer = true)
    {
        var id = timerIdGenerator.NewId();
        var removeTimerFunc = removeTimer ? this.RemoveTimerCache : null;
        var timer = TimerTaskObject.Rent().Init(id, action, removeTimerFunc, runClearInfo);
        var timeoutId = this.TimerCall(milliSecond, timer);
        this.timerDict[id] = timer;
        this.timeoutIdMaps[id] = timeoutId;
        return id;
    }

    /// <inheritdoc/>
    public long TimerCall(long milliSecond, Action action)
    {
        return this.TimerCall(milliSecond, action, true);
    }

    /// <inheritdoc/>
    public long TimerCall<T>(long milliSecond, Action<T> action, T args)
    {
        var action2 = () =>
        {
            action.Invoke(args);
        };
        return this.TimerCall(milliSecond, action2);

    }

    /// <inheritdoc/>
    public long IntervalTimerCall(long milliSecond, Action action)
    {
        long id = 0;
        IProxarTimerTask timer = null!;
        var nextCallTime = FrameTimeHelper.GetMilliSeconds() + milliSecond;
        var action2 = () =>
        {
            this.RemoveTimer(id, recycle: false);
            nextCallTime += milliSecond;
            var next = Math.Max(0, nextCallTime - FrameTimeHelper.GetMilliSeconds());
            var timeout = this.TimerCall(next, timer);


            this.timerDict.Add(id, timer!);
            this.timeoutIdMaps[id] = timeout;

            action.Invoke();
        };
        id = this.TimerCall(milliSecond, action2, false, removeTimer: false);
        timer = this.timerDict[id];
        return id;
    }

    /// <inheritdoc/>
    public long IntervalTimerCall<T>(long milliSecond, Action<T> action, T args)
    {
        var action2 = () =>
        {
            action.Invoke(args);
        };
        return this.IntervalTimerCall(milliSecond, action2);
    }

    /// <inheritdoc/>
    public ZFTask Delay(long milliSecond)
    {
        var ts = ZFTask.CreateZFTask();
        this.TimerCall(milliSecond, ts);
        return ts;
    }

    private async Task DelayAction(int milliSecond, ZFTask ts)
    {
        var hashedWheelTimer = TimerManager.Instance.GetHashedWheelTimer();
        await hashedWheelTimer.Delay(milliSecond);

        this.GetSynchronization()?.Post(ts.SetResult);
    }

    private void RemoveTimer(long id)
    {
        this.RemoveTimer(id, true);
    }

    private void RemoveTimer(long id, bool recycle)
    {
        var timer = this.timerDict.GetValueOrDefault(id);
        this.timerDict.Remove(id);
        this.timeoutIdMaps.Remove(id);
        if (recycle)
        {
            timer?.CheckReturnOrDispose();
        }
    }


    /// <inheritdoc/>
    public void CancelTimer(long id)
    {
        if (!this.timerDict.TryGetValue(id, out var timer))
        {
            return;
        }
        var timeoutId = this.timeoutIdMaps[id];
        timer.Cancel();
        this.timerDict.Remove(id);
        this.timeoutIdMaps.Remove(id);
        this.CancelTimeout(timeoutId, timer, IProxarTimerTaskExtensions.CancelTimerCallBackDelegateCache);
    }


    /// <inheritdoc/>
    public void CancelAllTimer()
    {
        var timerInfo = this.timerDict;
        this.timerDict = new Dictionary<long, IProxarTimerTask>();
        if (!this.delayRemoveOnCancel)
        {
            this.CancelAllTimerAndImmediatelyRemove(timerInfo);
        }
        else
        {
            this.CancelAllTimerAndDelayRemove(timerInfo);
        }
    }

    private void CancelAllTimerAndImmediatelyRemove(Dictionary<long, IProxarTimerTask> timerInfo)
    {
        foreach (var (id, timer) in timerInfo)
        {
            timer.Cancel();
            var timeoutId = this.timeoutIdMaps[id];
            this.timeoutIdMaps.Remove(id);
            this.CancelTimeout(timeoutId, timer, IProxarTimerTaskExtensions.CancelTimerCallBackDelegateCache);
        }
    }

    private void CancelAllTimerAndDelayRemove(Dictionary<long, IProxarTimerTask> timerInfo)
    {
        var capacity = this.waitRemoveTimerIdQueue.Count
            + timerInfo.Count;
        this.waitRemoveTimerIdQueue.EnsureCapacity(capacity);
        foreach (var (id, timer) in timerInfo)
        {
            this.waitCancelTimerDict[id] = timer;
            timer.Cancel();
            this.waitRemoveTimerIdQueue.Enqueue(id);
        }
        this.RegisterDelayRemove();
    }

    /// <inheritdoc/>
    protected override void DisposeResources()
    {
        this.CancelAllTimer();
    }

    private void RemoveAllTimer()
    {
        this.CancelAllTimer();
        this.ExecuteRemoveAll();
    }

    private void ExecuteRemoveAll()
    {
        var count = this.waitRemoveTimerIdQueue.Count;
        this.ExecuteRemoveTimer(count);
    }

    private void ExecuteRemoveTimer(int count)
    {
        for (int i = 0; i < count; i++)
        {
            var id = this.waitRemoveTimerIdQueue.Dequeue();
            var timer = this.waitCancelTimerDict[id];
            var timeoutId = this.timeoutIdMaps[id];

            this.waitCancelTimerDict.Remove(id);
            this.timeoutIdMaps.Remove(id);

            this.CancelTimeout(timeoutId, timer, IProxarTimerTaskExtensions.CancelTimerCallBackDelegateCache);
        }
    }

    private void ExecuteDelayRemove()
    {
        this.registerDelayRemoveAction = false;

        var count = Math.Min(this.delayRemovePerCallRemoveCount,
            this.waitRemoveTimerIdQueue.Count);
        this.ExecuteRemoveTimer(count);

        if (this.waitRemoveTimerIdQueue.Count != 0)
        {
            this.RegisterDelayRemove();
        }
    }
    private void RegisterDelayRemove()
    {
        if (this.registerDelayRemoveAction)
        {
            return;
        }
        this.registerDelayRemoveAction = true;
        this.RegisterDelayRemoveTimer(this.ExecuteDelayRemove);
    }

    private void RegisterDelayRemoveTimer(Action action)
    {
        this.GetSynchronization()?.Post(action);
    }

    /// <inheritdoc/>
    public bool HasTimer(long id)
    {
        if (!this.timerDict.ContainsKey(id))
        {
            return false;
        }
        var timer = this.timerDict[id];
        if (timer.IsCancel())
        {
            return false;
        }
        return true;
    }
}