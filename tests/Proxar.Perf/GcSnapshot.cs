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

public struct GcDiff
{
    public int Gen0;
    public int Gen1;
    public int Gen2;
}

/// <summary>GC 快照</summary>
public struct GcSnapshot
{
    public int Gen0;
    public int Gen1;
    public int Gen2;
    public long PauseUs;
    public double HeapMb;

    public static GcSnapshot Capture(long previousPauseNs = 0)
    {
        var info = GC.GetGCMemoryInfo();
        long pauseNs = 0;
        for (int i = 0; i < info.PauseDurations.Length; i++)
        {
            pauseNs += info.PauseDurations[i].Ticks / 100; // 100ns tick -> ns
        }

        return new GcSnapshot
        {
            Gen0 = GC.CollectionCount(0),
            Gen1 = GC.CollectionCount(1),
            Gen2 = GC.CollectionCount(2),
            PauseUs = pauseNs / 1000 - previousPauseNs,
            HeapMb = info.HeapSizeBytes / (1024.0 * 1024.0),
        };
    }

    public static GcDiff Diff(GcSnapshot gcSnapshot)
    {
        var gc = Capture();

        var diff = new GcDiff()
        {
            Gen0 = gc.Gen0 - gcSnapshot.Gen0,
            Gen1 = gc.Gen1 - gcSnapshot.Gen1,
            Gen2 = gc.Gen2 - gcSnapshot.Gen2,
        };
        return diff;
    }
}
