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



/*
 * Copyright 2026 Proxar
 * SPDX-License-Identifier: Apache-2.0
 */

using FluentAssertions;
using Proxar.ServiceCore;
using Proxar.Tasks;
using Proxar.Time;
using Proxar.Timer;
using System.Diagnostics;

namespace ServiceIntegrationTesting;

internal partial class TestService_FrameTime : ServiceBase
{
    /// <summary>
    /// 首次调用时间，不会为零
    /// </summary>
    [ServiceMethod]
    private void FirstCall_SetsCacheAndReturnsNonZero()
    {
        var ms = FrameTimeHelper.GetMilliSeconds();
        var sec = FrameTimeHelper.GetSeconds();

        ms.Should().BeGreaterThan(0);
        sec.Should().BeGreaterThan(0);

        // 验证缓存已被设置（但不能直接访问内部字段，此处仅通过行为间接验证）
        // 再次调用应返回相同值，证明缓存生效
        var ms2 = FrameTimeHelper.GetMilliSeconds();
        var sec2 = FrameTimeHelper.GetSeconds();
        ms2.Should().Be(ms);
        sec2.Should().Be(sec);

        TestResultHelper.SetFinishTest();
    }

    /// <summary>
    /// 同步块内多次调用 GetMilliSeconds 返回相同值。
    /// </summary>
    [ServiceMethod]
    private void SyncBlock_SameMilliSeconds()
    {
        var first = FrameTimeHelper.GetMilliSeconds();
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < 1000)
        {
            var current = FrameTimeHelper.GetMilliSeconds();
            current.Should().Be(first);
        }
        TestResultHelper.SetFinishTest();
    }

    /// <summary>
    /// 同步块内多次调用 GetSeconds 返回相同值。
    /// </summary>
    [ServiceMethod]
    private void SyncBlock_SameSeconds()
    {
        var first = FrameTimeHelper.GetSeconds();
        var stopwatch = Stopwatch.StartNew();
        while (stopwatch.ElapsedMilliseconds < 3000)
        {
            var current = FrameTimeHelper.GetSeconds();
            current.Should().Be(first);
        }
        TestResultHelper.SetFinishTest();
    }

    /// <summary>
    /// 先 GetMilliSeconds 再 GetSeconds，以及相反顺序，验证一致性。
    /// 由于整数除法，GetSeconds * 1000 ≤ GetMilliSeconds < (GetSeconds+1)*1000
    /// </summary>
    [ServiceMethod]
    private async ZFTask MilliSecondConsistency_BothOrders()
    {
        // 顺序1：先毫秒后秒
        var ms = FrameTimeHelper.GetMilliSeconds();
        var sec = FrameTimeHelper.GetSeconds();
        (sec * 1000L).Should().BeLessOrEqualTo(ms);
        ((sec + 1) * 1000L).Should().BeGreaterThan(ms);

        await TimerActorSingleton.Current.Delay(1000);
        // 顺序2：先秒后毫秒
        var sec2 = FrameTimeHelper.GetSeconds();
        var ms2 = FrameTimeHelper.GetMilliSeconds();
        (sec2 * 1000L).Should().BeLessOrEqualTo(ms2);
        ((sec2 + 1) * 1000L).Should().BeGreaterThan(ms2);

        TestResultHelper.SetFinishTest();
    }

    /// <summary>
    /// 缓存未重置时，即使真实时间推进，仍返回旧缓存。
    /// 通过忙等约500ms（不触发异步）验证。
    /// </summary>
    [ServiceMethod]
    private void CacheNotReset_TimeDoesNotChange()
    {
        var firstMs = FrameTimeHelper.GetMilliSeconds();
        var firstSec = FrameTimeHelper.GetSeconds();

        // 忙等约400ms，不调用任何时间方法，也不触发异步
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < 3000)
        {
            // 空转
        }

        var secondMs = FrameTimeHelper.GetMilliSeconds();
        var secondSec = FrameTimeHelper.GetSeconds();

        secondMs.Should().Be(firstMs);
        secondSec.Should().Be(firstSec);

        TestResultHelper.SetFinishTest();
    }

    /// <summary>
    /// 异步后时间刷新测试。
    /// </summary>
    [ServiceMethod]
    private async ZFTask AfterAsync_TimeRefreshes(int times)
    {
        var previousMs = FrameTimeHelper.GetMilliSeconds();
        for (int i = 0; i < times; i++)
        {
            await TimerActorSingleton.Current.Delay(50);
            var currentMs = FrameTimeHelper.GetMilliSeconds();
            currentMs.Should().BeGreaterThan(previousMs);
            // 新同步块内连续调用应固定
            var sameMs = FrameTimeHelper.GetMilliSeconds();
            sameMs.Should().Be(currentMs);
            previousMs = currentMs;
        }
        TestResultHelper.SetFinishTest();
    }
}