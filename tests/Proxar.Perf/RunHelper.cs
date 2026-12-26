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


using System.Diagnostics;

namespace Proxar.Perf;

public static partial class RunHelper
{
    public static bool DetailCallData = false;

    public static long ElapsedNanoseconds(long startTimestamp, long endTimestamp)
    {
        long delta = endTimestamp - startTimestamp;
        return (long)Math.Round((double)delta * 1_000_000_000.0 / Stopwatch.Frequency);
    }

    public static long TimestampDeltaToNanoseconds(long timestampDelta)
    {
        return (long)Math.Round((double)timestampDelta * 1_000_000_000.0 / Stopwatch.Frequency);
    }
}
