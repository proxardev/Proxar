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

public sealed class TierDataWriter : DataWriter<TierData>
{
    private static readonly string[] s_columns =
        { "tier","run", "actorcount", "fanout", "calls", "messages", "elapsed_ns", "gen0", "gen1", "gen2" ,"failures"};
    public override string[] Columns => s_columns;
    public TierDataWriter(string path) : base(path) { }

    protected override void OnWriteTier(StreamWriter writer, ref TierData metaData)
    {
        writer.Write(metaData.Tier); writer.Write(',');
        writer.Write(metaData.Run); writer.Write(',');
        writer.Write(metaData.ActorCount); writer.Write(',');
        writer.Write(metaData.Fanout); writer.Write(',');
        writer.Write(metaData.Calls); writer.Write(',');
        writer.Write(metaData.Messages); writer.Write(',');
        writer.Write(metaData.ElapsedNs); writer.Write(',');
        writer.Write(metaData.gcDiff.Gen0); writer.Write(',');
        writer.Write(metaData.gcDiff.Gen1); writer.Write(',');
        writer.Write(metaData.gcDiff.Gen2); writer.Write(',');
        writer.Write(metaData.Failures); writer.Write(',');
    }
}
