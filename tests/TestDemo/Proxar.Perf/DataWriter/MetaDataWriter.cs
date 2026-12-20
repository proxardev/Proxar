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

public sealed class MetaDataWriter : DataWriter<MetaData>
{
    private static readonly string[] s_columns =
        { "payload_kind", "payload_bytes", "serialize_kind"};
    public override string[] Columns => s_columns;
    public MetaDataWriter(string path) : base(path) { }

    protected override void OnWriteTier(StreamWriter writer, ref MetaData metaData)
    {
        writer.Write(metaData.PayloadKind); writer.Write(',');
        writer.Write(metaData.PayloadBytes); writer.Write(',');
        writer.Write(metaData.SerializeKind); writer.Write(',');
    }
}
