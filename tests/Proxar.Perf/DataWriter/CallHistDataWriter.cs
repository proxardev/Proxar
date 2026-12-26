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

public sealed class CallHistDataWriter : DataWriter<CallHistData>
{
    public static readonly string[] _columns = { "tier", "run", "cost_hist" };

    public CallHistDataWriter(string path) : base(path)
    {
    }

    public override string[] Columns => _columns;
    protected override void OnWriteTier(StreamWriter writer, ref CallHistData callHistData)
    {
        writer.Write(callHistData.Tier); writer.Write(',');
        writer.Write(callHistData.Run); writer.Write(',');
        writer.Write('"');
        var first = true;
        foreach (var r in callHistData.Counts)
        {
            if (!first)
            {
                writer.Write(',');
            }
            first = false;
            writer.Write(r);
        }
        writer.Write('"');
    }
}


public struct CallHistData
{
    public int Tier;
    public int Run;
    public IEnumerable<int> Counts;
}