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

/// <summary>
/// 原始往返耗时落盘：每个回包一行，聚合交给绘图侧算。
/// 列口径固定（tier,actorcount,fanout,cost_ns），绘图脚本依赖它。
/// </summary>
public sealed class CallDataWriter : DataWriter<CallData>
{
    public static readonly string[] _columns = { "tier", "cost_ns" };

    public CallDataWriter(string path) : base(path)
    {
    }

    public override string[] Columns => _columns;
    protected override void OnWriteTier(StreamWriter writer, ref CallData callData)
    {
        foreach (var r in callData.resultRecords)
        {
            if (r?.cost == null)
            {
                continue;
            }
            foreach (var timestampDelta in r.cost)
            {
                if (timestampDelta <= 0)
                {
                    continue;
                }
                var ns = RunHelper.TimestampDeltaToNanoseconds(timestampDelta);
                writer.Write(callData.Tier); writer.Write(',');
                writer.WriteLine(ns);
            }
        }
    }
}



public struct CallData
{
    public int Tier;
    public IEnumerable<ResultRecord> resultRecords;
}