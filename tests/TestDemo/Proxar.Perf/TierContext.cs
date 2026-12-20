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


namespace Proxar.Perf;

/// <summary>一档测试的上下文，写进每行 CSV。</summary>
public sealed class TierContext
{
    public string RunId { get; init; } = "";
    public string Mode { get; init; } = "inproc";
    public string SweepName { get; init; } = "";
    public int TierIndex { get; init; }
    public int ActorCount { get; init; }
    public int FanOut { get; init; }
    public int PayloadBytes { get; init; }
    public int Rounds { get; init; }

    /// <summary>本档一轮的消息总数 = actors × rounds × fanOut，即主图横轴口径。</summary>
    public long TotalMessages { get; init; }

    /// <summary>同一轮内在途的 RPC 数 = actors × fanOut。</summary>
    public int Inflight { get; init; }
}