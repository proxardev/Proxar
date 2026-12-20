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


using System.Collections;
using System.Runtime.CompilerServices;

namespace Proxar.AppHost;

/// <summary>
/// 覆盖 workerId ∈ [0, MaxWorkers) 的位图，底层用 System.Collections.BitArray。
/// 默认 MaxWorkers = 2^14 = 16384，数据 2048 字节（+约 32 字节封装），常驻 L1。
/// 只读场景无需任何同步；运行期并发增删需外部对 Add/Remove 加锁，Contains 可无锁并发读。
/// </summary>
internal sealed class WorkerIdBitmap
{
    public const int DefaultMaxWorkers = 1 << 14;   // 16384

    private readonly BitArray _bits;
    private readonly int _maxWorkers;

    public int MaxWorkers => _maxWorkers;

    public WorkerIdBitmap() : this(DefaultMaxWorkers) { }

    public WorkerIdBitmap(int maxWorkers)
    {
        if (maxWorkers <= 0)
            throw new ArgumentOutOfRangeException(
                nameof(maxWorkers), maxWorkers, "maxWorkers must be > 0.");

        _maxWorkers = maxWorkers;
        _bits = new BitArray(maxWorkers);
    }

    // ---------- 单点操作 ----------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(int workerId)
    {
        CheckRange(workerId);
        _bits.Set(workerId, true);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Remove(int workerId)
    {
        CheckRange(workerId);
        _bits.Set(workerId, false);
    }

    /// <summary>
    /// 判断 workerId 是否在集合中。越界抛 ArgumentOutOfRangeException。
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Contains(int workerId)
    {
        CheckRange(workerId);
        return _bits.Get(workerId);
    }

    // ---------- 辅助 ----------

    public void ForEach(Action<int> action)
    {
        if (action is null) throw new ArgumentNullException(nameof(action));

        for (int i = 0; i < _maxWorkers; i++)
            if (_bits.Get(i)) action(i);
    }

    public int Count()
    {
        int n = 0;
        for (int i = 0; i < _maxWorkers; i++)
            if (_bits.Get(i)) n++;
        return n;
    }

    public void Clear() => _bits.SetAll(false);

    // ---------- 冷路径 ----------

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void CheckRange(int workerId)
    {
        if ((uint)workerId >= (uint)_maxWorkers)
            ThrowOutOfRange(workerId);
    }

    private void ThrowOutOfRange(int id)
        => throw new ArgumentOutOfRangeException(
               nameof(id), id, $"workerId must be in [0, {_maxWorkers}).");
}