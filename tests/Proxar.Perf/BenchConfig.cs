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

using MessagePack;

namespace Proxar.Perf;

/// <summary>本次压测的固定项（所有档位共用）。</summary>
public sealed class BenchConfig
{
    /// <summary>消息体大小（字节）。负载扫描时由框架覆盖。</summary>
    /// 

    [Key(1)]
    public int PayloadBytes { get; set; } = 256;
}


/// <summary>
/// 横轴档位序列。所有 Sweep 都要求返回 IEnumerator&lt;int&gt;：测试框架按 MoveNext 逐档推进，
/// 因此调用方可以写生成器（yield），也可以给一个预算好的列表。
/// </summary>
public interface ISweepAxis
{

    /// <summary>每个 actor 每轮向多少个不同目标各发一个包（fan-out）。</summary>

    IEnumerator<int> GetFanOuts();

    /// <summary>被测 actor 数量。</summary>
    IEnumerator<int> GetActorCounts();

    int TierRuns { get; }
}
