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
 * [FIX-A] 生产者侧"按需 + 定量"唤醒。没有任何周期性唤醒、没有心跳线程。
 *
 * 只看三个量的关系来决定唤醒几个线程：
 *      需要数 need = 就绪队列里待取的服务数(ready) − 已醒着、会自己去取活的线程数(awake)
 *      实际唤醒  toWake = clamp(need, 0, 已睡着的线程数(parked))
 *
 *   - 醒着的线程已能覆盖就绪服务 → 一个都不叫（绝大多数消息走这条路径，零唤醒）；
 *   - 活比人多 → 一次把差额补齐（可以一次叫醒多个），而不是"来一条消息叫一个"；
 *   - 没人睡着（都在忙）→ 无处可叫；正在跑的线程干完手上这轮会自己去全局队列取。
 *
 * 唤醒是"定向"的：直接 Set 某个睡着线程自己的 AutoResetEvent，不用共享信号量，
 * 因此不存在配额错配、不会唤醒不相干的线程；AutoResetEvent.Set 幂等，也不会累积配额。
 *
 * 防丢唤醒的协议（不需要任何心跳）：
 *   生产侧：先写 ready(入队) → 再读 parked/awake → 决定是否唤醒
 *   消费侧：先写 parked(登记睡觉) → 再读 ready → 有活就不睡
 * 两侧的先后顺序保证：要么生产侧看到"有人睡着"从而叫醒它，要么消费侧看到"有活"从而不睡。
 */

namespace Proxar.ServiceCore.Dispatch;

internal class ThreadStateRecord
{
    public int FullWork;

    public void SetFullWork(int fullWork)
    {
        Volatile.Write(ref FullWork, fullWork);
    }
}
