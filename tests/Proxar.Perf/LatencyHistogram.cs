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


using System.Globalization;
using System.Text;

namespace Proxar.Perf;

/// <summary>
/// Turns the per-actor <c>List&lt;long&gt; cost</c> samples into ONE fixed-boundary
/// logarithmic histogram of cost_ns. Bucket boundaries are
/// <c>[2^(k/Scale), 2^((k+1)/Scale))</c> nanoseconds, so the relative bucket width is
/// constant at <c>2^(1/64) ≈ 1.09%</c> (64 buckets per octave). 2240 buckets =
/// 35 octaves = an upper bound of 2^35 ns = 34.36 s; anything above that is clamped
/// into the last (overflow) bucket instead of being lost.
///
/// Buckets and Scale are the HISTOGRAM CONTRACT: every tier, every run and every batch
/// must use the same values, otherwise counts cannot be added across runs and the
/// resulting percentiles are not comparable. RttPlotter references these constants
/// directly, so there is a single source of truth.
///
/// Why a histogram instead of one CSV row per sample: the only thing the plotter needs
/// from the raw costs is P50/P99. A percentile only needs "how many samples fell below
/// this value", so storing frequencies rather than the samples themselves turns N rows
/// into one row of a fixed number of integers, independent of N.
/// </summary>
public static class LatencyHistogram
{
    public const int Buckets = 2240;
    public const double Scale = 64.0;

    /// <summary>cost_ns -&gt; bucket index. Pure arithmetic (Math.Log2 + cast + clamp),
    /// no allocation, no culture dependency. Called once per sample.</summary>
    private static int BucketOf(long costNs)
    {
        if (costNs < 1) costNs = 1;
        double b = Math.Log2(costNs) * Scale;
        if (b < 0) return 0;
        if (b >= Buckets) return Buckets - 1;
        return (int)b;
    }

    /// <summary>
    /// The main entry: pass every actor's ResultRecord for ONE tier, get the merged
    /// frequency list for that tier.
    ///
    /// Allocation budget = ONE int[Buckets] (the returned List's backing array) plus the
    /// single small IEnumerator produced by foreach over IEnumerable&lt;ResultRecord&gt;.
    /// Nothing is allocated per sample: no intermediate list, no boxing of longs, no
    /// string building, no I/O. The loop is an array index increment, cheaper than the
    /// GetTimestamp() call that produced the sample.
    ///
    /// Call this AFTER t1 (outside the measured window) if the writer keeps the raw
    /// lists; or keep only the counts and drop the lists entirely.
    /// </summary>
    public static List<int> Build(IEnumerable<ResultRecord> records, List<int> counts)
    {
        counts.Clear();
        counts.EnsureCapacity(Buckets);
        for (int i = 0; i < Buckets; i++)
        {
            counts.Add(0);
        }

        foreach (var r in records)
        {
            if (r == null) continue;
            var cost = r.cost;
            if (cost == null) continue;
            for (int i = 0; i < cost.Count; i++)
            {
                var ns = RunHelper.TimestampDeltaToNanoseconds(cost[i]);
                int k = BucketOf(ns);
                counts[k] = counts[k] + 1;       // List indexer get/set: no allocation
            }
        }
        return counts;
    }

    private static void Clear(int[] counts) => Array.Clear(counts, 0, Buckets);

    /// <summary>Bucket counts are additive: adding the counts of several runs is exactly
    /// equivalent to merging their samples and recomputing percentiles. Percentiles
    /// themselves are NOT additive (never average several P99 values).</summary>
    public static void MergeInto(IReadOnlyList<int> src, IList<int> dst)
    {
        int n = Math.Min(src.Count, Math.Min(dst.Count, Buckets));
        for (int k = 0; k < n; k++) dst[k] = dst[k] + src[k];
    }

    public static long Total(IReadOnlyList<int> counts)
    {
        long t = 0;
        for (int k = 0; k < counts.Count; k++) t += counts[k];
        return t;
    }

    /// <summary>Percentile in MILLISECONDS (matches Sample.Us / RttPlotter's P50/P99).
    /// Walks cumulative counts to the crossing bucket, then interpolates linearly
    /// inside it. Uses q*total (histogram convention), whereas the raw-sample
    /// Percentile() in RttPlotter uses q*(n-1); the difference is below 1/n.</summary>
    public static double PercentileMs(IReadOnlyList<int> counts, double q)
    {
        long total = Total(counts);
        if (total == 0) return double.NaN;

        double target = q * total;
        double acc = 0;
        for (int k = 0; k < counts.Count; k++)
        {
            int n = counts[k];
            if (acc + n >= target)
            {
                double frac = n == 0 ? 0 : (target - acc) / n;
                double lo = Math.Pow(2.0, k / Scale) / 1e6;
                double hi = Math.Pow(2.0, (k + 1) / Scale) / 1e6;
                return lo + frac * (hi - lo);
            }
            acc += n;
        }
        return Math.Pow(2.0, counts.Count / Scale) / 1e6;   // overflow bucket
    }

    /// <summary>One CSV field: comma-joined invariant integers. Quote it when writing,
    /// e.g. writer.Write('"' + Serialize(counts) + '"'). Called once per tier, AFTER
    /// the measured window, so its allocations cannot perturb the measurement.</summary>
    public static string Serialize(IReadOnlyList<int> counts)
    {
        var sb = new StringBuilder(counts.Count * 3);
        for (int k = 0; k < counts.Count; k++)
        {
            if (k > 0) sb.Append(',');
            sb.Append(counts[k].ToString(CultureInfo.InvariantCulture));
        }
        return sb.ToString();
    }

    /// <summary>The histogram column name used in the CSV. "cost_ns_s" is ambiguous
    /// (it looks like several nanosecond values); this field holds FREQUENCIES for
    /// the cost_ns axis, so the name says what it is. RttPlotter also accepts the
    /// legacy aliases "cost_ns_s" and "cost_ns_buckets" when reading.</summary>
    public const string ColumnName = "cost_hist";
}
