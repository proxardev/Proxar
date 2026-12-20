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

public sealed class ResultWriter : IDisposable
{
    public TierDataWriter TierDataWriter { get; }
    public MetaDataWriter MetaDataWriter { get; }
    public CallDataWriter CallDataWriter { get; }
    public CallHistDataWriter CallHistDataWriter { get; }

    public ResultPaths ResultPaths { get; private set; }

    public ResultWriter(ResultPaths resultPaths)
    {
        ResultPaths = resultPaths;
        MetaDataWriter = new MetaDataWriter(ResultPaths.Meta);
        TierDataWriter = new TierDataWriter(ResultPaths.Tier);
        CallDataWriter = new CallDataWriter(ResultPaths.Call);
        CallHistDataWriter = new CallHistDataWriter(ResultPaths.Hist);
    }

    public void Dispose()
    {
        MetaDataWriter.Dispose();
        TierDataWriter.Dispose();
        CallDataWriter.Dispose();
        CallHistDataWriter.Dispose();
    }
}
