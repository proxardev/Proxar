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

using ScottPlot;
using ScottPlot.Plottables;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Proxar.Perf;

/// <summary>
/// Reads the results / histogram CSV + optional tier/case-meta CSVs and writes vector figures.
///
/// Inputs, one per granularity:
///   * results ("*_call.csv"): "tier", "cost_ns" only, one row per sample.
///     OPTIONAL when a histogram CSV is supplied; it is then used only as a control;
///   * histogram ("*_hist.csv"): "tier", "cost_hist" (optionally "run"), one row per
///     tier. "cost_hist" is a quoted comma-separated list of bucket counts produced by
///     LatencyHistogram; RttPlotter uses LatencyHistogram.Buckets / Scale as the single
///     source of truth for the boundaries. When this path is supplied and has rows, the
///     latency panels are built from it; otherwise the raw-sample path is used
///     (back-compatible). Column aliases accepted on read: "cost_hist", "cost_ns_s",
///     "cost_ns_buckets"; "run" is optional and merged by tier.
///     When BOTH a usable histogram and a usable "*_call.csv" are present, the raw
///     samples are ALSO read as a control: one overlay figure and four extra columns
///     in the data tables quantify how much the histogram's P50/P99 differ from the
///     exact sorted-sample percentiles. The main figures always stay histogram-based.
///     With csvPath == null (or a missing file) NO control is attempted: no overlay
///     figure, no deviation columns, just the histogram-based main figures.
///   * tier data ("*_tier.csv"): "tier", "run", "actorcount", "fanout", "calls",
///     "messages", "elapsed_ns", "gen0", "gen1", "gen2", "failures", one row per
///     (tier, run) when "run" is present. All additive columns (calls, messages,
///     elapsed_ns, Gen*, failures) are SUMMED per tier; actorcount/fanout are
///     whole-run constants taken from the first row. "actorcount" counts
///     requester-echo PAIRS, not physical actors (1 pair = 2 actors: 1 requester +
///     1 echo); "fanout" is calls per pair. Without a "run" column the
///     legacy one-row-per-tier, last-row-wins behaviour is kept. "run" in the input
///     is a 0-based SEQUENCE NUMBER; "runs" in the outputs is a COUNT of rows summed
///     for that tier. The plotter derives the count itself - no "runs" field is needed
///     in the case meta, and no second source of truth is introduced.
///   * case meta ("*_meta.csv"): whole-run configuration such as "payload_kind",
///     "payload_bytes", "serialize_kind", one header + one value row. Column names
///     are treated as data, so adding a knob on the writer side needs no plotter
///     change: unknown columns still land in the Run configuration table.
/// Tier is the join key: load, actor count and throughput denominators all come from
/// the tier file, never from the results file. "elapsed_ns" is the wall-clock duration
/// of one (tier, run) window (start to all call-responses completed); the Gen* columns
/// and "failures" are Diff deltas / event counts for that same window. Summing them
/// gives the same window the histogram CSV covers (its bucket counts are merged per
/// tier), so latency, throughput and GC always describe the same set of runs:
/// qps = Σcalls / Σelapsed_ns is the wall-clock rate over every run of the tier.
/// Case meta is shown in the footnote (key fields) and in _data.md / _data.csv
/// (every field).
///
/// "calls" = number of call-responses, "messages" = total packets including the
/// responses (= 2 * calls exactly). One call-response is two messages. Throughput is
/// derived here (in Build), from measured columns, never written by the benchmark:
///   qps   = calls    / (elapsed_ns / 1e9)   calls/s
///   msgps = messages / (elapsed_ns / 1e9)   msg/s
/// Both are independent readings from the tier file; msgps is NOT a 2*qps estimate.
///
/// Layout: the two main panels are placed SIDE BY SIDE (nested svg viewports) rather
/// than stacked. Both share the same X axis (total calls), so a shared horizontal
/// axis is what the eye actually compares. Their Y axes are deliberately NOT shared -
/// latency is ms and GC is a count, and merging those onto one axis is exactly the
/// dual-axis ambiguity this plotter was rewritten to avoid. The throughput panel is a
/// separate third figure with its own single Y axis.
///
/// Figures keep the plot area clean: no per-point (x,y) labels. Every figure carries a
/// THREE-LINE footnote, strictly classified by what kind of information it is:
///   line 1 "Conditions:" = machine / runtime environment (where it ran);
///   line 2 "Setup:"      = how it was run - case configuration (payload kind / bytes /
///                          serialization), the concurrency & load design (pairs,
///                          physical actors, fanout) AND the repetition & aggregation
///                          structure (runs per tier, additive columns summed). These
///                          all answer "how was it run", so they never go on the
///                          environment or reading-hints lines;
///   last line            = how to READ the axes (units, GC per-run average, QPS definition),
///                          plus where exact values live on the combined / control /
///                          failures figures.
/// The GC and failures panels show the per-run average (summed count / runs) while the
/// tables keep the summed counts; their Y-axis labels carry the run count, so a standalone
/// panel is never read as "one run produced this many events". Figure = trend, table =
/// exact numbers. Machine/runtime/startup facts come from BenchmarkEnvironment.Capture();
/// only the domain-specific reading hints and the setup tag are assembled here.
///
/// Files written (GC panel skipped when tier data missing / GC all-zero; throughput panel
/// skipped when "elapsed_ns" missing or not usable for every tier):
///   * &lt;name&gt;.svg           - combined: latency | GC, side by side
///   * &lt;name&gt;_latency.svg   - latency panel alone, full canvas
///   * &lt;name&gt;_gc.svg        - GC panel alone, full canvas
///   * &lt;name&gt;_throughput.svg - throughput panel alone, with a peak note
///   * &lt;name&gt;_latency_compare.svg - histogram vs. raw-sample P50/P99 overlay,
///     only when both sources are usable (with the max deviation noted top-right)
///   * &lt;name&gt;_failures.svg   - failed call-responses per tier, only when at least
///     one tier has a non-zero count (the Markdown summary is always written)
///   * &lt;name&gt;_data.csv      - exact per-tier values, machine readable
///   * &lt;name&gt;_data.md       - same values as Markdown tables + the actor/load model
///     section and peak, failure, run-coverage and deviation summaries. The
///     "## Run coverage" note appears only when tier and histogram files disagree
///     on how many runs a tier has.
/// </summary>
public static class RttPlotter
{
    /// <summary>One sample from the results CSV. The only per-sample facts are the tier
    /// it belongs to and its round-trip cost; everything else lives in meta.</summary>
    private readonly record struct Sample(int Tier, double Us);

    /// <summary>One tier of the tier CSV, aggregated over every run of that tier.
    /// ElapsedNs is the summed wall-clock window used for throughput; Calls/Messages
    /// are the summed load counts; Gen* and Failures are summed Diff deltas / event
    /// counts for that same window. ActorCount/FanOut are whole-run constants;
    /// ActorCount is the requester-echo pair count (physical actors = 2 * ActorCount).
    /// Runs = how many (tier, run) rows were summed into this row (1 for legacy files);
    /// "run" in the input is a 0-based sequence number, "runs" here is a COUNT, not an id.</summary>
    private readonly record struct MetaRow(
        int Tier, int ActorCount, int FanOut, long Calls, long Messages, long ElapsedNs,
        long Gen0, long Gen1, long Gen2, long Failures, int Runs);

    /// <summary>Whole-run configuration from the small "meta" CSV. Columns are data, not a
    /// fixed schema: every (name, value) pair is kept, so a new knob added by the writer
    /// automatically reaches the tables without editing this file. Three well-known names
    /// are picked out for the footnote; everything is optional and missing reads as "".
    /// The file is one header row + one value row (a trailing comma is tolerated).</summary>
    private sealed class CaseMeta
    {
        public IReadOnlyList<KeyValuePair<string, string>> Pairs { get; }
        private readonly Dictionary<string, string> _byName;

        public static CaseMeta Empty { get; } = new CaseMeta(Array.Empty<KeyValuePair<string, string>>());

        private CaseMeta(IReadOnlyList<KeyValuePair<string, string>> pairs)
        {
            Pairs = pairs;
            _byName = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var kv in pairs)
                if (kv.Key.Length > 0) _byName[kv.Key] = kv.Value;
        }

        public string Get(string name) => _byName.TryGetValue(name, out var v) ? v : string.Empty;
        public bool HasAny => Pairs.Count > 0;

        public static CaseMeta Read(string? path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return Empty;
            using var reader = new StreamReader(path, new UTF8Encoding(false));
            string? header = reader.ReadLine();
            if (header == null) return Empty;

            string[] names = header.Split(',').Select(s => s.Trim().Trim('\r')).ToArray();
            while (reader.ReadLine() is { } line)
            {
                if (line.Trim().Length == 0) continue;
                string[] f = line.Split(',');
                var pairs = new List<KeyValuePair<string, string>>();
                for (int i = 0; i < names.Length; i++)
                {
                    if (names[i].Length == 0) continue;          // trailing comma / blank column
                    string v = i < f.Length ? f[i].Trim().Trim('\r') : string.Empty;
                    pairs.Add(new KeyValuePair<string, string>(names[i], v));
                }
                return new CaseMeta(pairs);                      // first value row wins
            }
            return Empty;
        }

        /// <summary>Two-column Markdown table, same shape as the Environment table.</summary>
        public string ToMarkdown()
        {
            var sb = new StringBuilder();
            sb.AppendLine("| Property | Value |");
            sb.AppendLine("|---|---|");
            foreach (var kv in Pairs)
                sb.Append("| ").Append(EscapeCell(kv.Key)).Append(" | ")
                  .Append(EscapeCell(kv.Value)).Append(" |").AppendLine();
            return sb.ToString();
        }
    }

    /// <summary>A curve that needs an end label: display name + the scatter it belongs to.</summary>
    private readonly record struct Series(string Name, Scatter Sc);

    /// <summary>Everything the panel fillers need, so the combined and standalone
    /// figures are guaranteed to be built from identical data and limits.</summary>
    private readonly record struct Model(
        double[] Xs,
        double[] P50,
        double[] P99,
        int[] TierOf,
        long[] Gen0,
        long[] Gen1,
        long[] Gen2,
        long[] ElapsedNs,
        long[] Calls,
        long[] Messages,
        int[] ActorsOf,
        int[] FanOutOf,
        double[] Qps,
        double[] Msgps,
        double[] QpsStdDev,
        bool HasThroughput,
        int PeakIndex,
        double PeakQps,
        double PeakMsgps,
        double PeakAtX,
        double GcCeil,
        bool HasGc,
        double XMax,
        int Actors,
        CaseMeta Case,
        double[]? RawP50,
        double[]? RawP99,
        long[] Failures,
        int[] Runs,
        string? RunCoverageNote)
    {
        public int Count => Xs.Length;
        /// <summary>True when a raw-sample control was readable alongside the histogram.</summary>
        public bool HasComparison => RawP50 != null && RawP99 != null && RawP50.Length == Count;
        /// <summary>A failures figure is only worth drawing when something actually failed;
        /// the table column and the Markdown summary are always produced.</summary>
        public bool HasFailures => Failures.Any(v => v > 0);
        /// <summary>How many runs were summed per tier, for footnotes and axis labels.
        /// "3" when every tier has the same count, "2-3" when one is short (e.g. a
        /// failed run that was correctly not written out).</summary>
        public string RunsLabel
        {
            get
            {
                if (Runs.Length == 0) return "1";
                int lo = Runs.Min(), hi = Runs.Max();
                return lo == hi ? lo.ToString(Fmt) : lo.ToString(Fmt) + "-" + hi.ToString(Fmt);
            }
        }
        public bool UniformRuns => Runs.Length > 0 && Runs.Min() == Runs.Max();
    }

    /// <summary>Invariant culture for EVERYTHING. ScottPlot's default tick formatter uses
    /// CultureInfo.InvariantCulture internally, so a machine culture of de-DE / hu-HU would
    /// otherwise render "1.000.000" while our own labels render "1,000,000" - mixed separators
    /// in one figure. Pinning the culture makes output byte-identical on any machine.</summary>
    private static readonly CultureInfo Fmt = CultureInfo.InvariantCulture;

    private const string Font = "Arial";
    private const string Blue = "#1a73e8";
    private const string Orange = "#e8710a";
    private const string Grey = "#5f6368";
    private const string Teal = "#12a4a4";
    private const string Magenta = "#c5225e";
    private const string XLabel = "Total calls";
    private const int FooterLineH = 26;           // baseline pitch for caption lines
    private const int FooterBase = 20;            // top padding above the first line
    private const string FooterColor = "#5f6368";
    private const string HintColor = "#80868b";

    /// <summary>Back-compatible entry: the second argument is the per-tier file, no case meta.</summary>
    public static IReadOnlyList<string> Plot(string? csvPath, string? tierPath)
        => Plot(csvPath, tierPath, null, null, null);

    /// <summary>Entry point. csvPath = raw results ("*_call.csv"), tierPath = per-tier data
    /// ("*_tier.csv"), casePath = whole-run configuration ("*_meta.csv"), histPath = the
    /// histogram CSV produced by LatencyHistogram ("*_hist.csv"). Any argument may be null
    /// as long as at least one path (or stemOverride) is usable; see ResolveOutput for the
    /// naming fallback. stemOverride lets the caller pass one common stem (e.g.
    /// ResultPaths.Stem) so every output shares a name with the inputs.
    /// When histPath has rows, P50/P99 come from the histogram; csvPath is then read as an
    /// OPTIONAL control (only if the file actually exists) to build one overlay figure and
    /// four deviation columns. csvPath == null is the plain histogram-only run: no control,
    /// no comparison figure, no deviation columns.
    /// Returns the paths written: combined first, then the standalone panels.</summary>
    public static IReadOnlyList<string> Plot(string? csvPath, string? tierPath, string? casePath,
                                             string? stemOverride = null, string? histPath = null)
    {
        var model = Build(csvPath, tierPath, casePath, histPath);
        var env = BenchmarkEnvironment.Capture();      // one snapshot per run, reused by every artifact
        string conditions = ConditionsLine(env);
        string caseLine = CaseLine(model.Case, model);

        (string dir, string stem) = ResolveOutput(csvPath, tierPath, casePath, histPath, stemOverride);
        Directory.CreateDirectory(dir);
        var written = new List<string>();

        // ---------------- 1. standalone panels: the only things ScottPlot renders ----------------
        var latOnly = NewPlot();
        FillLatency(latOnly, model, compact: false);
        string latPath = Path.Combine(dir, stem + "_latency.svg");
        SaveSvg(latOnly, latPath, 1500, 930);

        string? gcPath = null;
        if (model.HasGc)
        {
            var gcOnly = NewPlot();
            FillGc(gcOnly, model, compact: false);
            gcPath = Path.Combine(dir, stem + "_gc.svg");
            SaveSvg(gcOnly, gcPath, 1500, 930);
        }

        // Independent third figure: never merged into the two-panel combined canvas,
        // otherwise the merged width would grow to 4500 and the footnote would shrink
        // again in a fit-to-window browser view.
        string? tpPath = null;
        if (model.HasThroughput)
        {
            var tpOnly = NewPlot();
            FillThroughput(tpOnly, model, compact: false);
            tpPath = Path.Combine(dir, stem + "_throughput.svg");
            SaveSvg(tpOnly, tpPath, 1500, 930);
            // One note in the empty top-right margin; not a per-point label.
            AppendPeakNote(tpPath, 1500, PeakNote(model));
        }

        // ---------------- 1b. control figure: histogram vs. exact raw samples ----------------
        // Only when BOTH sources are usable. The histogram stays the source for every
        // main figure; this one exists purely to answer "how much did bucketing cost".
        // It is a separate figure, never merged into the two-panel combined canvas.
        string? cmpPath = null;
        if (model.HasComparison && CountComparable(model) >= 1)
        {
            var cmp = NewPlot();
            FillCompare(cmp, model);
            cmpPath = Path.Combine(dir, stem + "_latency_compare.svg");
            SaveSvg(cmp, cmpPath, 1500, 930);
            AppendPeakNote(cmpPath, 1500, CompareNote(model));
        }

        // ---------------- 1c. failures figure: only when something failed ----------------
        // An all-zero series would be a flat line at 0 and carries no information.
        // The Markdown table column + "## Failures" summary are written unconditionally.
        string? failPath = null;
        if (model.HasFailures)
        {
            var failOnly = NewPlot();
            FillFailures(failOnly, model);
            failPath = Path.Combine(dir, stem + "_failures.svg");
            SaveSvg(failOnly, failPath, 1500, 930);
            AppendPeakNote(failPath, 1500, FailureNote(model));
        }

        // ---------------- 2. combined figure: latency | GC, side by side ----------------
        // Multiplot has no SVG export: Render() yields a raster Image, and neither Multiplot
        // nor Image exposes SaveSvg. Instead compose the two finished vector panels as nested
        // <svg x=... y=...> viewports (standard SVG 1.1). Zero extra rendering, zero
        // dependency on any unverified API, and both Y axes stay independent as intended.
        string combined = Path.Combine(dir, stem + ".svg");
        int combinedW = CombineSideBySide(latPath, gcPath, combined, 1500, 930);

        // ---------------- 3. footnote per figure ----------------
        // Pure SVG text injection: no ScottPlot API involved, so it works on any build
        // and on the composed document as well as on the standalone panels.
        // Line 1 = machine/runtime conditions, line 2 ("Setup:") = case configuration
        // (payload etc.) + runs / aggregation structure, last line = how to read the
        // axes (or a short two-source legend on the control / failures figures).
        // The Setup line always carries the run count, so the footnote is always three
        // lines even when no case-meta file was supplied.
        AppendFooter(combined, combinedW, 930, conditions, caseLine, ReadingLine(model, stem, wide: true));
        AppendFooter(latPath, 1500, 930, conditions, caseLine, ReadingLine(model, stem, wide: false));
        if (gcPath != null) AppendFooter(gcPath, 1500, 930, conditions, caseLine, ReadingLine(model, stem, wide: false));
        if (tpPath != null) AppendFooter(tpPath, 1500, 930, conditions, caseLine, ReadingLine(model, stem, wide: false));
        if (cmpPath != null) AppendFooter(cmpPath, 1500, 930, conditions, caseLine, CompareReadingLine(stem));
        if (failPath != null) AppendFooter(failPath, 1500, 930, conditions, caseLine, FailureReadingLine(stem));

        // ---------------- 4. exact per-point values, off the figure ----------------
        WriteDataTable(model, dir, stem, env);

        written.Add(combined);
        written.Add(latPath);
        if (gcPath != null) written.Add(gcPath);
        if (tpPath != null) written.Add(tpPath);
        if (cmpPath != null) written.Add(cmpPath);
        if (failPath != null) written.Add(failPath);
        written.Add(Path.Combine(dir, stem + "_data.csv"));
        written.Add(Path.Combine(dir, stem + "_data.md"));

        return written;
    }

    /// <summary>Resolves the output directory and stem when csvPath is null.
    /// Historical behaviour is kept when csvPath or stemOverride is present: csvPath
    /// supplies the directory, a stemOverride carrying its own directory wins, and
    /// plain csvPath naming is unchanged. In a histogram-only run the stem falls back
    /// to the histogram / tier / meta file with its known suffix stripped, so all
    /// artifacts still share one name instead of becoming "xxx_hist_latency.svg".</summary>
    private static (string Dir, string Stem) ResolveOutput(
        string? csvPath, string? tierPath, string? casePath, string? histPath, string? stemOverride)
    {
        // Directory: an input file wins; a stemOverride with its own directory overrides
        // it (same rule as the original code). No anchor at all is a caller bug.
        string? basePath = FirstNonBlank(csvPath, histPath, tierPath, casePath);
        string? overrideDir = !string.IsNullOrWhiteSpace(stemOverride) &&
                              !string.IsNullOrEmpty(Path.GetDirectoryName(stemOverride!))
            ? Path.GetDirectoryName(Path.GetFullPath(stemOverride!)) : null;
        if (basePath == null && overrideDir == null)
            throw new ArgumentException(
                "At least one of csvPath / tierPath / casePath / histPath / stemOverride is required.");
        string dir = overrideDir ?? Path.GetDirectoryName(Path.GetFullPath(basePath!))!;

        // Stem: the shared stem, else the legacy csvPath name, else a fallback input
        // with its granularity suffix removed. csvPath is deliberately NOT stripped -
        // that would rename artifacts for existing callers.
        string stem;
        if (!string.IsNullOrWhiteSpace(stemOverride))
            stem = Path.GetFileNameWithoutExtension(stemOverride!);
        else if (!string.IsNullOrWhiteSpace(csvPath))
            stem = Path.GetFileNameWithoutExtension(csvPath!);
        else
            stem = StripCsvSuffix(Path.GetFileNameWithoutExtension(
                FirstNonBlank(histPath, tierPath, casePath)!));

        return (dir, stem.Length > 0 ? stem : "result");
    }

    private static string? FirstNonBlank(params string?[] paths)
    {
        foreach (var p in paths)
            if (!string.IsNullOrWhiteSpace(p)) return p;
        return null;
    }

    /// <summary>Strips one known granularity suffix from a bare file name.</summary>
    private static string StripCsvSuffix(string name)
    {
        foreach (string suffix in new[] { "_hist", "_tier", "_meta", "_call" })
        {
            if (name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                return name.Substring(0, name.Length - suffix.Length);
        }
        return name;
    }

    // ---------------------------------------------------------------- model

    private static Model Build(string? csvPath, string? tierPath, string? casePath, string? histPath)
    {
        var metaByTier = ReadMeta(tierPath, out var perRunQps);
        var caseMeta = CaseMeta.Read(casePath);
        var (hist, histRows) = ReadHistogram(histPath);

        int[] tierOf;
        double[] p50, p99;

        if (hist.Count > 0)
        {
            // Histogram source: one row per tier already holds the whole distribution.
            // The tier file still supplies the X value; a tier missing from either side
            // cannot be placed and is skipped.
            tierOf = metaByTier.Keys.Where(hist.ContainsKey).OrderBy(t => t).ToArray();
            if (tierOf.Length == 0)
                throw new InvalidOperationException("No tier in the histogram CSV matches a row in the tier CSV");
            p50 = tierOf.Select(t => LatencyHistogram.PercentileMs(hist[t], 0.50)).ToArray();
            p99 = tierOf.Select(t => LatencyHistogram.PercentileMs(hist[t], 0.99)).ToArray();
        }
        else
        {
            // Raw-sample source (back-compatible): results CSV has only (tier, cost_ns),
            // so tier is the grouping key and the meta row supplies every other fact.
            if (string.IsNullOrWhiteSpace(csvPath))
                throw new InvalidOperationException(
                    "No histogram CSV and no results CSV: pass histPath or csvPath with tier data.");
            var rows = Read(csvPath!);
            var groups = rows.GroupBy(r => r.Tier)
                             .Where(g => metaByTier.ContainsKey(g.Key))
                             .OrderBy(g => g.Key).ToList();
            if (groups.Count == 0)
                throw new InvalidOperationException($"No tier in {csvPath} matches a row in the tier CSV");
            tierOf = groups.Select(g => g.Key).ToArray();
            p50 = groups.Select(g => Percentile(OrderedUs(g), 0.50)).ToArray();
            p99 = groups.Select(g => Percentile(OrderedUs(g), 0.99)).ToArray();
        }

        // Histogram is the source for the figures; the raw results file is an OPTIONAL
        // control whose exact sorted-sample percentiles are aligned to the same tierOf.
        // A missing / malformed / partial call.csv never fails the run (try/catch inside).
        double[]? rawP50 = null, rawP99 = null;
        if (hist.Count > 0)
        {
            var control = TryReadRawControl(csvPath, tierOf);
            if (control != null) { rawP50 = control.Value.P50; rawP99 = control.Value.P99; }
        }

        var meta = tierOf.Select(t => metaByTier[t]).ToArray();

        long[] Col(Func<MetaRow, long> pick) => meta.Select(pick).ToArray();
        long[] elapsed = Col(r => r.ElapsedNs);
        long[] calls = Col(r => r.Calls);
        long[] messages = Col(r => r.Messages);
        int[] actorsOf = meta.Select(r => r.ActorCount).ToArray();
        int[] fanOutOf = meta.Select(r => r.FanOut).ToArray();

        // X axis = calls (call-responses), matching the QPS numerator. "messages"
        // includes responses and would double every X position; it is used for msg/s.
        var xs = calls.Select(v => (double)v).ToArray();
        int last = xs.Length - 1;
        double step = xs.Length >= 2 ? xs[last] - xs[last - 1] : Math.Max(1, xs[last] / 4);
        double xMax = (xs[last] + step) * 1.08;

        // GC / failures panels plot the per-run average, so the shared ceiling is
        // computed on averaged counts; the tables keep the summed integers.
        double maxAvg = MaxGcAvg(metaByTier, tierOf);
        double ceil = NiceCeilD(maxAvg);

        // Throughput is derived here, not in the benchmark: CSVs keep raw quantities only,
        // so a unit decision (calls vs. messages) never invalidates recorded results.
        // Both rates come straight from measured meta columns over the same elapsed_ns
        // window - msgps is NOT computed as 2*qps, so no rounding tail is introduced
        // by an assumed factor of two.
        var qps = new double[xs.Length];
        var msgps = new double[xs.Length];
        int valid = 0, peakIndex = -1;
        double peakQps = 0, peakMsgps = 0, peakAtX = 0;
        for (int i = 0; i < xs.Length; i++)
        {
            double sec = elapsed[i] / 1e9;
            if (sec <= 0 || calls[i] <= 0) continue;   // missing / bad elapsed_ns
            qps[i] = calls[i] / sec;
            msgps[i] = messages[i] / sec;
            valid++;
            if (qps[i] > peakQps)
            {
                peakQps = qps[i]; peakMsgps = msgps[i]; peakAtX = xs[i]; peakIndex = i;
            }
        }
        // Require a valid window for EVERY tier: one zero would otherwise draw a fake
        // collapse to 0 in the middle of the curve. A missing window simply means no
        // throughput figure this run (old meta files keep working unchanged).
        bool hasThroughput = valid == xs.Length && valid > 0;

        int[] runs = meta.Select(r => r.Runs).ToArray();
        double[] qpsStdDev = tierOf.Select(t =>
            perRunQps.TryGetValue(t, out var rates) ? SampleStdDev(rates) : 0).ToArray();

        // Cross-check the two files that both carry the run dimension. Only meaningful
        // when the tier file actually has a "run" column (Runs > 1): a legacy
        // one-row-per-tier file may legitimately face a multi-run histogram.
        string? runCoverage = null;
        if (hist.Count > 0 && runs.Any(v => v > 1))
        {
            var bad = new List<string>();
            foreach (int t in tierOf)
            {
                int h = histRows.TryGetValue(t, out int n) ? n : 0;
                int m = metaByTier[t].Runs;
                if (h != m) bad.Add($"tier {t}: tier file {m}, histogram {h}");
            }
            if (bad.Count > 0)
                runCoverage = "Run coverage mismatch (additive columns and bucket counts " +
                              "then describe different sets of runs): " + string.Join("; ", bad) + ".";
        }

        return new Model(
            xs, p50, p99, tierOf,
            Col(r => r.Gen0), Col(r => r.Gen1), Col(r => r.Gen2),
            elapsed, calls, messages, actorsOf, fanOutOf,
            qps, msgps, qpsStdDev, hasThroughput, peakIndex, peakQps, peakMsgps, peakAtX,
            ceil, maxAvg > 0, xMax, actorsOf[0], caseMeta, rawP50, rawP99,
            Col(r => r.Failures), runs, runCoverage);
    }

    // ---------------------------------------------------------------- panels

    /// <summary>Latency panel. compact = inside a side-by-side multiplot: shorter title and
    /// smaller text, because the panel is roughly half the width of a standalone figure.</summary>
    private static void FillLatency(Plot p, Model m, bool compact)
    {
        var series = new List<Series>();

        series.Add(new Series("P50", AddCurve(p, m.Xs, m.P50, Blue, 2.5f,
            LinePattern.Solid, MarkerShape.FilledCircle, "P50 (median)")));
        series.Add(new Series("P99", AddCurve(p, m.Xs, m.P99, Orange, 2.5f,
            LinePattern.Dashed, MarkerShape.FilledTriangleUp, "P99 (tail)")));

        p.Title(compact ? "Round-trip latency"
                        : "Round-trip latency vs. total calls");
        StyleAxis(p.Axes.Bottom, XLabel, 0, m.XMax, "G", null);
        StyleAxis(p.Axes.Left, "Round-trip time (ms)", 0, null, "N0", Blue);
        Finish(p, series, Alignment.UpperLeft, compact);
    }

    private static void FillGc(Plot p, Model m, bool compact)
    {
        var series = new List<Series>();

        TryAddGcLine(p, m.Xs, AvgPerRun(m.Gen0, m.Runs), Grey, MarkerShape.FilledDiamond, "Gen0", series);
        TryAddGcLine(p, m.Xs, AvgPerRun(m.Gen1, m.Runs), Teal, MarkerShape.FilledSquare, "Gen1", series);
        TryAddGcLine(p, m.Xs, AvgPerRun(m.Gen2, m.Runs), Magenta, MarkerShape.FilledTriangleUp, "Gen2", series);

        p.Title(compact ? "GC collections"
                        : "GC collections vs. total calls");
        StyleAxis(p.Axes.Bottom, XLabel, 0, m.XMax, "G", null);
        StyleAxis(p.Axes.Left, $"Collections per run (avg of {m.RunsLabel} runs)", 0, m.GcCeil, "F1", null);
        Finish(p, series, Alignment.UpperLeft, compact);
    }

    /// <summary>Throughput panel: one line only. meta "messages" is exactly 2 * "calls",
    /// so msgps is a constant factor of qps and drawing both would duplicate the same
    /// shape. Exact msg/s lives in the data tables. "M" mode renders 1,500,000 as 1.5M.</summary>
    private static void FillThroughput(Plot p, Model m, bool compact)
    {
        var series = new List<Series>();
        series.Add(new Series("QPS", AddCurve(p, m.Xs, m.Qps, Blue, 2.5f,
            LinePattern.Solid, MarkerShape.FilledCircle, "Throughput (calls/s)")));

        p.Title(compact ? "Throughput"
                        : "Throughput vs. total calls");
        StyleAxis(p.Axes.Bottom, XLabel, 0, m.XMax, "G", null);
        StyleAxis(p.Axes.Left, "Throughput (calls/s)", 0, null, "M", null);
        Finish(p, series, Alignment.UpperLeft, compact);
    }

    /// <summary>Control overlay: histogram P50/P99 against exact sorted-sample P50/P99,
    /// on the SAME X positions as the main latency figure (XMax is reused, so the two
    /// figures can be compared side by side). Only tiers where both sources have a value
    /// are drawn - no NaN gaps, so nothing depends on renderer gap behaviour.
    /// Four curves all go through AddCurve: no new ScottPlot API is introduced.</summary>
    private static void FillCompare(Plot p, Model m)
    {
        int n = CountComparable(m);
        var xs = new double[n];
        var h50 = new double[n];
        var h99 = new double[n];
        var r50 = new double[n];
        var r99 = new double[n];
        int j = 0;
        for (int i = 0; i < m.Count; i++)
        {
            if (double.IsNaN(m.RawP50![i]) || double.IsNaN(m.RawP99![i])) continue;
            xs[j] = m.Xs[i];
            h50[j] = m.P50[i]; h99[j] = m.P99[i];
            r50[j] = m.RawP50[i]; r99[j] = m.RawP99[i];
            j++;
        }

        var series = new List<Series>();
        series.Add(new Series("P50 hist", AddCurve(p, xs, h50, Blue, 2.5f,
            LinePattern.Solid, MarkerShape.FilledCircle, "P50 (histogram)")));
        series.Add(new Series("P99 hist", AddCurve(p, xs, h99, Orange, 2.5f,
            LinePattern.Dashed, MarkerShape.FilledTriangleUp, "P99 (histogram)")));
        series.Add(new Series("P50 raw", AddCurve(p, xs, r50, Teal, 2.2f,
            LinePattern.Solid, MarkerShape.FilledSquare, "P50 (raw samples)")));
        series.Add(new Series("P99 raw", AddCurve(p, xs, r99, Magenta, 2.2f,
            LinePattern.Dashed, MarkerShape.FilledDiamond, "P99 (raw samples)")));

        p.Title("Histogram vs. raw samples");
        StyleAxis(p.Axes.Bottom, XLabel, 0, m.XMax, "G", null);
        StyleAxis(p.Axes.Left, "Round-trip time (ms)", 0, null, "N0", Blue);
        Finish(p, series, Alignment.UpperLeft, compact: false);
    }

    /// <summary>Failures panel: one line, averaged per run (summed count / runs), on the
    /// same X positions as every other figure. Only built when at least one tier is
    /// non-zero. Uses the same AddCurve / StyleAxis / Finish path as the other panels -
    /// no new ScottPlot API.</summary>
    private static void FillFailures(Plot p, Model m)
    {
        var series = new List<Series>();
        double[] avg = AvgPerRun(m.Failures, m.Runs);
        series.Add(new Series("Failures", AddCurve(p, m.Xs, avg,
            Magenta, 2.5f, LinePattern.Solid, MarkerShape.FilledCircle, "Failed call-responses")));

        p.Title("Failed call-responses vs. total calls");
        StyleAxis(p.Axes.Bottom, XLabel, 0, m.XMax, "G", null);
        StyleAxis(p.Axes.Left, $"Failures per run (avg of {m.RunsLabel} runs)", 0,
                  NiceCeilD(avg.Max()), "F1", Magenta);
        Finish(p, series, Alignment.UpperLeft, compact: false);
    }

    // ---------------------------------------------------------------- helpers

    private static double[] OrderedUs(IGrouping<int, Sample> g) => g.Select(r => r.Us).OrderBy(v => v).ToArray();

    private static Plot NewPlot()
    {
        var p = new Plot();
        p.Axes.Left.TickLabelStyle.FontName = Font;
        p.Axes.Bottom.TickLabelStyle.FontName = Font;
        p.Axes.Left.Label.FontName = Font;
        p.Axes.Bottom.Label.FontName = Font;
        p.Axes.SetLimitsY(0, 0);               // placeholder; StyleAxis sets real limits
        return p;
    }

    private static Scatter AddCurve(Plot p, double[] xs, double[] ys, string hex, float width,
                                    LinePattern pattern, MarkerShape marker, string legend)
    {
        var sc = p.Add.Scatter(xs, ys);
        sc.Color = Color.FromHex(hex);
        sc.LineWidth = width;
        sc.LinePattern = pattern;
        sc.MarkerSize = 6;
        sc.MarkerShape = marker;
        sc.LegendText = legend;
        return sc;
    }

    /// <summary>Single-Y-axis styling: no locale-dependent separators, no scientific notation.
    /// tickColor tints the axis ticks to match its series (null = neutral).</summary>
    private static void StyleAxis(IAxis axis, string label, double min, double? max,
                                  string numericFormat, string? tickColor)
    {
        axis.Label.Text = label;
        axis.Label.ForeColor = Color.FromHex("#202124");
        axis.Label.FontSize = 15;
        axis.TickLabelStyle.FontSize = 12;
        if (tickColor != null) axis.TickLabelStyle.ForeColor = Color.FromHex(tickColor);
        // LabelStyle has no NumericFormatString in this build -> use the tick generator's
        // label formatter so the separator never comes from the machine culture (de-DE
        // would otherwise render "1.000.000"). Modes: "N0" (thousands separators),
        // "G" (plain integer), "M" (compact 1.5M / 250k for large throughput axes),
        // "F1" (one decimal, fractional ticks KEPT - for per-run average axes).
        //
        // On small ranges (GC axis 0..5) NumericAutomatic emits minor ticks at 0.5, 1.5,
        // 2.5 ... Formatting those with "N0" rounds them to the SAME integer as the
        // neighbouring major tick, so every label is painted twice at slightly offset
        // positions - the "5,5 / 4,4 / 3,3 ..." duplication on the GC panel. Integer
        // modes therefore suppress fractional ticks entirely; wide ranges (latency,
        // steps of 50) are unaffected. "F1" is the deliberate exception: average counts
        // are legitimately fractional (e.g. 0.7 Gen2 per run), so those ticks must be
        // labelled rather than dropped.
        if (axis.TickGenerator is ScottPlot.TickGenerators.NumericAutomatic num)
        {
            bool general = numericFormat == "G";
            bool compact = numericFormat == "M";
            bool oneDecimal = numericFormat == "F1";
            num.LabelFormatter = pos =>
            {
                if (oneDecimal) return pos.ToString("F1", Fmt);
                double rounded = Math.Round(pos);
                if (Math.Abs(pos - rounded) > 1e-6) return string.Empty;
                return general ? rounded.ToString(Fmt)
                     : compact ? Compact(rounded)
                     : rounded.ToString("N0", Fmt);
            };
        }
        axis.Min = min;
        if (max.HasValue) axis.Max = max.Value;
    }

    /// <summary>Arithmetic mean per run of a summed event count: Σ count / runs of that tier.
    /// Dividing by EACH tier's own run count (not a global constant) keeps the figure correct
    /// when a tier is short a run. The tables keep the summed integers as the exact values.</summary>
    private static double[] AvgPerRun(long[] sums, int[] runs)
        => sums.Select((v, i) => runs[i] > 0 ? v / (double)runs[i] : 0).ToArray();

    /// <summary>Adds the GC line only if the series has at least one non-zero point (an all-zero
    /// series would produce a flat line at 0 that only clutters the figure).</summary>
    private static void TryAddGcLine(Plot plot, double[] xs, double[] values, string hex, MarkerShape marker,
                                     string name, List<Series> series)
    {
        if (values.All(v => v <= 0)) return;

        var sc = plot.Add.Scatter(xs, values);
        sc.Axes.YAxis = plot.Axes.Left;
        sc.Color = Color.FromHex(hex);
        sc.LineWidth = 2.2f;
        sc.MarkerSize = 5;
        sc.MarkerShape = marker;
        sc.LegendText = name;
        series.Add(new Series(name, sc));
    }

    /// <summary>Highest per-run average across the three Gen series; used for the shared
    /// GC Y-axis ceiling. Returns 0 only when no GC happened at all.</summary>
    private static double MaxGcAvg(Dictionary<int, MetaRow> map, int[] tierOf)
    {
        double max = 0;
        foreach (var t in tierOf)
        {
            if (!map.TryGetValue(t, out var g)) continue;
            double n = Math.Max(1, g.Runs);
            max = Math.Max(max, Math.Max(g.Gen0 / n, Math.Max(g.Gen1 / n, g.Gen2 / n)));
        }
        return max;
    }

    private static void Finish(Plot p, List<Series> series, Alignment legendPos, bool compact)
    {
        p.Legend.IsVisible = true;
        p.Legend.Alignment = legendPos;
        p.Legend.FontSize = compact ? 11 : 13;
        p.Grid.IsVisible = true;                // DefaultGrid has no Enable() in this build
        AddEndLabels(p, series, compact);
    }

    private static void SaveSvg(Plot plot, string path, int width, int height)
        => plot.SaveSvg(path, width, height);

    /// <summary>Composes two ScottPlot SVGs into one horizontal figure. A nested &lt;svg&gt;
    /// with x/y is a standard SVG 1.1 viewport, so no re-rendering and no API risk.
    /// IDs in the right panel are prefixed to avoid &lt;defs&gt; collisions (clip paths etc.).</summary>
    private static int CombineSideBySide(string leftPath, string? rightPath, string outPath,
                                         int panelW, int panelH)
    {
        string left = InjectXY(StripProlog(File.ReadAllText(leftPath)), 0, 0);
        int totalW = rightPath is null ? panelW : panelW * 2;

        var sb = new StringBuilder();
        sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\"?>");
        sb.Append("<svg xmlns=\"http://www.w3.org/2000/svg\" ");
        sb.Append("xmlns:xlink=\"http://www.w3.org/1999/xlink\" ");
        sb.Append($"width=\"{totalW}\" height=\"{panelH}\" viewBox=\"0 0 {totalW} {panelH}\">");
        sb.Append(left);

        if (rightPath is not null)
        {
            string right = StripProlog(File.ReadAllText(rightPath));
            right = InjectXY(PrefixIds(right, "r_"), panelW, 0);
            sb.Append(right);
        }

        sb.Append("</svg>");
        File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
        return totalW;
    }

    // ---------------------------------------------------------------- footnote + data table

    /// <summary>Footnote line 1: ONLY runtime / machine conditions, phrase-style with a
    /// single separator and one leading "Conditions:". No actors, no metric definitions,
    /// no file pointers - those are the things that made the old one-liner read like a
    /// dump of "set" output. The CPU brand name is included; the CPUID signature and
    /// the finer GC/ThreadPool/DOTNET_* knobs stay in the Environment table of _data.md.</summary>
    private static string ConditionsLine(BenchmarkEnvironment.Snapshot env)
    {
        // RuntimeInformation.OSDescription on Windows is like
        // "Microsoft Windows 10.0.19045"; on Linux it can carry a very long kernel
        // build string. Keep the first three tokens so the line fits a 1500-wide panel.
        string os = string.Join(" ",
            env.OsDescription.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(3));

        // The old caption printed bare "X64/X64" with no label. Say what the two
        // values are, and collapse them when OS arch == process arch.
        string arch = env.OsArchitecture == env.ProcessArchitecture
            ? $"{env.OsArchitecture} (OS & process)"
            : $"{env.OsArchitecture}/{env.ProcessArchitecture} (OS/process)";

        // CPU brand string from BenchmarkEnvironment (Windows: registry
        // ProcessorNameString; Linux: /proc/cpuinfo "model name"). Strip the
        // trademark marks and collapse whitespace so the caption stays compact.
        // The CPUID signature ("Intel64 Family 6 Model 151 ...") is NOT the model
        // name - it cannot tell an i5 from an i7 - so it stays in the _data.md table.
        string cpu = Regex.Replace(env.Cpu ?? string.Empty, @"\((R|TM)\)", string.Empty);
        cpu = Regex.Replace(cpu, @"\s+", " ").Trim();

        var sb = new StringBuilder("Conditions: ");
        sb.Append(os).Append("  ·  ").Append(arch)
          .Append("  ·  ").Append(env.LogicalCores.ToString(Fmt)).Append(" cores");
        if (cpu.Length > 0) sb.Append("  ·  ").Append(cpu);
        sb.Append("  ·  ").Append(env.Framework)
          .Append("  ·  ServerGC ").Append(env.ServerGc ? "on" : "off");
        if (env.DebuggerAttached) sb.Append("  ·  debugger attached");
        return sb.ToString();
    }

    /// <summary>Footnote line 2, the "Setup" group: how this run was executed. Case
    /// configuration, concurrency/load design and repetition structure all answer
    /// "how was it run", so they share this line and never go on the environment or
    /// reading-hints lines. Never empty - the runs group is always known.</summary>
    private static string CaseLine(CaseMeta c, Model m)
    {
        var parts = new List<string>();
        string kind = c.Get("payload_kind"), bytes = c.Get("payload_bytes"), ser = c.Get("serialize_kind");
        if (kind.Length > 0)
        {
            parts.Add(kind + " payload");
        }
        if (bytes.Length > 0)
        {
            parts.Add(bytes + " B/direction");
        }
        if (ser.Length > 0)
        {
            parts.Add(ser);
        }

        var groups = new List<string>();
        string config = string.Join(", ", parts);
        if (config.Length > 0)
        {
            groups.Add(config);
        }
        groups.Add(DesignText(m));
        groups.Add("runs = " + m.RunsLabel + " per tier" +
                   (m.UniformRuns ? string.Empty : " (varies)") +
                   ", additive columns summed");
        return "Setup: " + string.Join("  ·  ", groups);
    }

    /// <summary>Concurrency and load design: pairs are requester-echo pairs, so the
    /// physical actor count is twice the pair count; fanout is calls per pair. Every
    /// number comes from the tier CSV, so a scaled fanout axis is reported as it was run.</summary>
    private static string DesignText(Model m)
    {
        var (pairs, actorTotal) = PairCounts(m);
        var (range, _) = FanoutRange(m);
        string load = range.Length > 0 ? "  ·  fanout = " + range + " calls/pair" : string.Empty;
        return "pairs = " + pairs + " (1 requester + 1 echo each, " + actorTotal + " actors total)" + load;
    }

    /// <summary>Pair count and physical actor count as display strings; a range is used
    /// when tiers disagree, which should not happen for a whole-run constant.</summary>
    private static (string Pairs, string Actors) PairCounts(Model m)
    {
        if (m.ActorsOf.Length == 0)
        {
            return ("0", "0");
        }
        int lo = m.ActorsOf.Min(), hi = m.ActorsOf.Max();
        string pairs = lo == hi ? lo.ToString(Fmt) : lo.ToString(Fmt) + ".." + hi.ToString(Fmt);
        string actors = lo == hi ? ((long)lo * 2).ToString(Fmt)
                                 : ((long)lo * 2).ToString(Fmt) + ".." + ((long)hi * 2).ToString(Fmt);
        return (pairs, actors);
    }

    /// <summary>First..last fanout and its step, read from the tier CSV. An empty step
    /// means the fanout axis is not evenly spaced.</summary>
    private static (string Range, string Step) FanoutRange(Model m)
    {
        if (m.FanOutOf.Length == 0)
        {
            return (string.Empty, string.Empty);
        }
        long first = m.FanOutOf[0], last = m.FanOutOf[^1];
        string range = first == last ? first.ToString(Fmt) : first.ToString(Fmt) + ".." + last.ToString(Fmt);
        if (m.Count < 2)
        {
            return (range, string.Empty);
        }
        long step = (long)m.FanOutOf[1] - first;
        for (int i = 2; i < m.Count; i++)
        {
            if ((long)m.FanOutOf[i] - m.FanOutOf[i - 1] != step)
            {
                return (range, string.Empty);
            }
        }
        return (range, step > 0 ? step.ToString(Fmt) : string.Empty);
    }

    /// <summary>Whether the summed load matches calls = fanout * pairs * runs.</summary>
    private static bool LoadIdentityHolds(Model m)
    {
        if (m.Count == 0)
        {
            return false;
        }
        for (int i = 0; i < m.Count; i++)
        {
            if (m.Calls[i] != (long)m.FanOutOf[i] * m.ActorsOf[i] * m.Runs[i])
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Markdown section fixing the pair/actor and fanout/load units, using only
    /// values read from the tier CSV. The per-tier tables stay free of unit prose.</summary>
    private static string ActorModelSection(Model m)
    {
        var (pairs, actorTotal) = PairCounts(m);
        var (range, step) = FanoutRange(m);
        var sb = new StringBuilder();
        sb.AppendLine("## Actor and load model");
        sb.AppendLine();
        sb.AppendLine("| Property | Value |");
        sb.AppendLine("|---|---:|");
        sb.AppendLine($"| Pairs (requester-echo pairs) | {pairs} |");
        sb.AppendLine($"| Physical actors | {actorTotal} (= 2 × pairs) |");
        sb.AppendLine("| One pair | 1 requester + 1 echo |");
        if (range.Length > 0)
        {
            sb.AppendLine("| Fanout | calls per pair, " + range +
                          (step.Length > 0 ? " (step " + step + ")" : string.Empty) + " |");
        }
        if (LoadIdentityHolds(m))
        {
            sb.AppendLine("| Total calls (X axis) | fanout × pairs × runs |");
        }
        sb.AppendLine("| Messages | 1 call-response = 2 messages |");
        sb.AppendLine();
        sb.AppendLine("`actorcount` in the tier CSV is the pair count, not the physical actor count; " +
                      "the `pairs` column in the tables below repeats it. Load, elapsed_ns, Gen* " +
                      "and failures columns in the tables are summed over every run of the tier; " +
                      "the GC and failures figures show the per-run average (summed count / runs).");
        sb.AppendLine();
        return sb.ToString();
    }

    /// <summary>Footnote last line: how to read the axes. The wide (combined) figure also
    /// names the data files where exact per-point values live.</summary>
    private static string ReadingLine(Model m, string stem, bool wide)
    {
        string s = "P50/P99: round-trip latency (ms)  ·  " +
                   (m.HasGc ? "GC: avg per run" : "GC: tier data unavailable");
        s += m.HasThroughput
            ? "  ·  QPS: calls/s from tier elapsed_ns (1 call-response = 2 messages)"
            : "  ·  QPS: elapsed_ns unavailable";
        if (wide) s += $"  ·  exact values: {stem}_data.csv / {stem}_data.md";
        return s;
    }

    /// <summary>Last footnote line for the control overlay. Deliberately SHORT: it names
    /// the two sources and their colours (the four legend entries already carry the
    /// details), instead of repeating the whole reading-hints line and risking a cut-off
    /// on the 1500-wide canvas.</summary>
    private static string CompareReadingLine(string stem)
        => "Overlay: P50/P99 from histogram (blue/orange) vs. exact raw samples (teal/magenta)" +
           $"  ·  exact values: {stem}_data.csv / {stem}_data.md";

    /// <summary>Last footnote line for the failures figure: short, like the control
    /// overlay's, so it cannot be cut off on the 1500-wide canvas.</summary>
    private static string FailureReadingLine(string stem)
        => "Failures: failed call-responses per run (avg over runs)" +
           $"  ·  exact values: {stem}_data.csv / {stem}_data.md";

    /// <summary>One line in the empty top-right margin of the failures figure: the worst
    /// per-run average and its tier. Summed per-tier counts live in the data tables.</summary>
    private static string FailureNote(Model m)
    {
        double[] avg = AvgPerRun(m.Failures, m.Runs);
        int worst = 0;
        for (int i = 1; i < m.Count; i++)
            if (avg[i] > avg[worst]) worst = i;
        return "Failures: " + avg[worst].ToString("F1", Fmt) + " per run (max)  ·  tier " +
               m.TierOf[worst].ToString(Fmt) + " @ " +
               m.Xs[worst].ToString("N0", Fmt) + " calls";
    }

    /// <summary>One line in the empty top-right margin of the control figure: the largest
    /// and mean relative deviation, so "how much did bucketing cost" is readable at a
    /// glance. Exact per-tier deltas live in the data tables, not on the curves.</summary>
    private static string CompareNote(Model m)
    {
        double max = 0, sum = 0;
        int cnt = 0;
        for (int i = 0; i < m.Count; i++)
        {
            if (double.IsNaN(m.RawP50![i]) || double.IsNaN(m.RawP99![i])) continue;
            var pairs = new[] { (Hist: m.P50[i], Raw: m.RawP50[i]), (Hist: m.P99[i], Raw: m.RawP99[i]) };
            foreach (var v in pairs)
            {
                if (v.Raw <= 0) continue;
                double d = Math.Abs(v.Hist - v.Raw) / v.Raw * 100.0;
                max = Math.Max(max, d);
                sum += d;
                cnt++;
            }
        }
        if (cnt == 0) return "Histogram vs. raw: no comparable tiers";
        return "Histogram vs. raw  ·  max |delta| " + max.ToString("F2", Fmt) +
               "%  ·  mean " + (sum / cnt).ToString("F2", Fmt) +
               "%  ·  " + (cnt / 2).ToString(Fmt) + " tiers";
    }

    /// <summary>Enlarges the root &lt;svg&gt; by a dynamic footer height and appends a divider
    /// plus the caption lines (normally 3: Conditions / Setup / reading hints). Empty
    /// lines are still dropped so a caller passing fewer captions cannot break layout.
    /// Only the ROOT tag is resized; nested viewports (combined figure) keep their own
    /// viewBox. One font size for all lines, hierarchy carried by labels and two colours.</summary>
    private static void AppendFooter(string path, int width, int height,
                                    string conditions, string caseLine, string reading)
    {
        var lines = new List<string>(3);
        if (conditions.Length > 0) lines.Add(conditions);
        if (caseLine.Length > 0) lines.Add(caseLine);
        if (reading.Length > 0) lines.Add(reading);
        if (lines.Count == 0) return;

        // FooterBase + one pitch per line + a little descent room for the last glyph.
        int footerH = FooterBase + FooterLineH * lines.Count + 6;

        string svg = File.ReadAllText(path);
        int rootStart = svg.IndexOf("<svg", StringComparison.OrdinalIgnoreCase);
        if (rootStart < 0) return;
        int rootEnd = svg.IndexOf('>', rootStart);
        if (rootEnd < 0) return;

        string rootTag = svg.Substring(rootStart, rootEnd - rootStart + 1);
        rootTag = Regex.Replace(rootTag, "height=\"([\\d.]+)\"", m =>
            "height=\"" + (double.Parse(m.Groups[1].Value, Fmt) + footerH).ToString(Fmt) + "\"");
        rootTag = Regex.Replace(rootTag, "viewBox=\"([-\\d.]+) ([-\\d.]+) ([\\d.]+) ([\\d.]+)\"", m =>
            "viewBox=\"" + m.Groups[1].Value + " " + m.Groups[2].Value + " " + m.Groups[3].Value + " " +
            (double.Parse(m.Groups[4].Value, Fmt) + footerH).ToString(Fmt) + "\"");
        svg = svg.Substring(0, rootStart) + rootTag + svg.Substring(rootEnd + 1);

        int close = svg.LastIndexOf("</svg>", StringComparison.OrdinalIgnoreCase);
        if (close < 0) return;

        // Hierarchy is carried by the leading labels and the two colours, NOT by font
        // size: dropping a line to a smaller size makes it unreadable once the 3000-wide
        // combined SVG is scaled to fit a typical window. One size for all lines.
        int size = width >= 2000 ? 18 : 14;
        var g = new StringBuilder();
        g.Append("<g>");
        g.Append($"<line x1=\"0\" y1=\"{height}\" x2=\"{width}\" y2=\"{height}\" stroke=\"#e8eaed\" stroke-width=\"1\"/>");
        for (int i = 0; i < lines.Count; i++)
        {
            // Last line = reading hints (lighter); conditions / case config use the darker grey.
            string color = i == lines.Count - 1 ? HintColor : FooterColor;
            int y = height + FooterBase + 8 + i * FooterLineH;
            g.Append($"<text x=\"16\" y=\"{y}\" font-family=\"{Font}\" font-size=\"{size}\" fill=\"{color}\">");
            g.Append(EscapeXml(lines[i]));
            g.Append("</text>");
        }
        g.Append("</g>");

        File.WriteAllText(path, svg.Insert(close, g.ToString()), new UTF8Encoding(false));
    }

    /// <summary>One short note in the empty top-right margin (throughput peak, or the
    /// histogram-vs-raw deviation on the control figure).
    /// Pure SVG text injection (no ScottPlot API), so it cannot break on a version bump.
    /// Baseline y=62 (was 34) keeps it BELOW the centred title instead of overlapping
    /// it; the legend is UpperLeft inside the plot area, so the right margin is free.</summary>
    private static void AppendPeakNote(string path, int width, string text)
    {
        string svg = File.ReadAllText(path);
        int close = svg.LastIndexOf("</svg>", StringComparison.OrdinalIgnoreCase);
        if (close < 0) return;
        string note = "<g><text x=\"" + (width - 16) + "\" y=\"62\" text-anchor=\"end\" " +
                      $"font-family=\"{Font}\" font-size=\"15\" fill=\"#202124\">" +
                      EscapeXml(text) + "</text></g>";
        File.WriteAllText(path, svg.Insert(close, note), new UTF8Encoding(false));
    }

    /// <summary>The "@" value is the X-axis quantity (calls), so the note can be read
    /// straight off the axis. Both rates come from meta columns over elapsed_ns.
    /// Rates are shown in compact form (1.01M / 2.03M), NOT as exact integers: printing
    /// two rounded integers side by side invites the reader to verify 2x by hand and
    /// "find" a 1-count discrepancy caused by independent N0 rounding. Exact integer
    /// rates live in the _data.md peak table.</summary>
    private static string PeakNote(Model m)
    {
        if (!m.HasThroughput) return string.Empty;
        return "Peak: " + Rate(m.PeakQps) + " calls/s  ·  " +
               Rate(m.PeakMsgps) + " msg/s  ·  @ " +
               m.PeakAtX.ToString("N0", Fmt) + " calls";
    }

    private static string EscapeXml(string s)
        => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>Markdown cell: a literal '|' would split the 2-column table.</summary>
    private static string EscapeCell(string s)
        => s.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");

    /// <summary>CSV cell: only quote when a delimiter / quote / newline is present.</summary>
    private static string CsvCell(string s)
        => s.IndexOf(',') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\n') >= 0 || s.IndexOf('\r') >= 0
            ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;

    /// <summary>"messages" is exactly 2 * "calls", so msg/s is exactly 2 * calls/s.
    /// Deriving the DISPLAYED msg/s from the DISPLAYED calls/s keeps the printed integers
    /// consistent: independent N0 rounding of the two raw rates used to produce pairs like
    /// 1,820,425 / 3,640,849, which reads as a made-up number. Raw rates stay in the CSV
    /// at F1 precision. If that 2x relationship ever changes, these helpers are the one
    /// place to fix.</summary>
    private static (string Q, string M) RatePair(double qps)
    {
        long q = (long)Math.Round(qps, MidpointRounding.AwayFromZero);
        return (q.ToString("N0", Fmt), (q * 2).ToString("N0", Fmt));
    }

    private static (string Q, string M) RatePairF1(double qps)
    {
        double q = Math.Round(qps, 1, MidpointRounding.AwayFromZero);
        return (q.ToString("F1", Fmt), (q * 2).ToString("F1", Fmt));
    }

    /// <summary>Signed relative error of the histogram reading against the exact
    /// sorted-sample percentile, in percent. Positive = histogram reads higher.
    /// A zero denominator degenerates to 0 instead of producing infinity in a table.</summary>
    private static double DeltaPct(double hist, double raw)
        => raw <= 0 ? 0 : (hist - raw) / raw * 100.0;

    /// <summary>Relative spread of the per-run QPS at one tier, in percent, against the
    /// summed (aggregate) QPS. Approximate by design: the strict denominator would be
    /// the arithmetic mean of the per-run rates, which is not materialized in the outputs.</summary>
    private static double SpreadPct(Model m, int i)
        => m.Qps[i] > 0 ? m.QpsStdDev[i] / m.Qps[i] * 100.0 : 0;

    /// <summary>Writes the exact per-tier values as a CSV and a Markdown table.
    /// Keeps the figure free of per-point labels while still giving every (x, y) out.
    /// "failures" is always a per-tier column plus a "## Failures" summary, even when
    /// every count is zero (only the failures FIGURE is skipped in that case). When a
    /// raw control exists, four extra columns and a short summary quantify how far the
    /// histogram's percentiles sit from the exact sorted-sample ones.</summary>
    private static void WriteDataTable(Model m, string dir, string stem, BenchmarkEnvironment.Snapshot env)
    {
        var csv = new StringBuilder();
        var md = new StringBuilder();
        bool cmp = m.HasComparison;

        // Case meta columns are appended to the per-tier CSV as whole-run constants so a
        // single file is self-describing. Names come from the file, not a hardcoded list.
        string caseHeader = string.Join(",", m.Case.Pairs.Select(kv => CsvCell(kv.Key)));
        string caseValues = string.Join(",", m.Case.Pairs.Select(kv => CsvCell(kv.Value)));
        string headSuffix = caseHeader.Length > 0 ? "," + caseHeader : string.Empty;
        string rowSuffix = caseValues.Length > 0 ? "," + caseValues : string.Empty;

        string cmpHeader = cmp ? ",p50_ms_raw,p99_ms_raw,p50_delta_pct,p99_delta_pct" : string.Empty;
        string cmpMdHead = cmp ? " P50 raw (ms) | P99 raw (ms) | P50 delta (%) | P99 delta (%) |" : string.Empty;
        string cmpMdRule = cmp ? "---:|---:|---:|---:|" : string.Empty;

        csv.AppendLine("tier,runs,calls,messages,pairs,fanout,elapsed_ms,p50_ms,p99_ms,qps,qps_stddev,msgps,gen0,gen1,gen2,failures" + headSuffix + cmpHeader);
        md.AppendLine($"# Per-tier data  ·  {stem}");
        md.AppendLine();
        // No SVG footnote copy here: Conditions / Setup / reading hints already live in
        // the Environment table, Actor and load model, Run configuration, the per-tier
        // column headers and the peak reading note as structured Markdown. The three-line
        // caption is built for the figure canvas only (AppendFooter), where it must travel
        // with a standalone SVG; repeating it as prose would render as one merged paragraph.
        md.Append(env.ToMarkdown());                 // full detail that the footnote cannot hold, as a 2-column table
        md.AppendLine();
        md.Append(ActorModelSection(m));
        if (m.Case.HasAny)
        {
            md.AppendLine("## Run configuration");
            md.AppendLine();
            md.Append(m.Case.ToMarkdown());          // every meta column, not just the three in the footnote
            md.AppendLine();
        }

        // Peak sits in the table, not on the curves: a single number is not a trend and
        // would just become another label to crowd the figure.
        if (m.HasThroughput)
        {
            var peak = RatePair(m.PeakQps);
            md.AppendLine("## Peak throughput");
            md.AppendLine();
            md.AppendLine("| Metric | Value |");
            md.AppendLine("|---|---:|");
            md.AppendLine($"| Peak QPS | {peak.Q} calls/s |");
            md.AppendLine($"| QPS StdDev (per-run) | {m.QpsStdDev[m.PeakIndex].ToString("N0", Fmt)} calls/s (≈{SpreadPct(m, m.PeakIndex).ToString("F0", Fmt)}% of QPS) |");
            md.AppendLine($"| Peak messages/s | {peak.M} msg/s |");
            md.AppendLine($"| At total calls | {m.PeakAtX.ToString("N0", Fmt)} calls |");
            md.AppendLine($"| At total messages | {m.Messages[m.PeakIndex].ToString("N0", Fmt)} messages |");
            md.AppendLine($"| Tier | {m.TierOf[m.PeakIndex]} |");
            md.AppendLine($"| Elapsed | {(m.ElapsedNs[m.PeakIndex] / 1e6).ToString("F3", Fmt)} ms |");
            md.AppendLine();
            md.AppendLine("Reading: QPS StdDev is the sample standard deviation of per-run throughput; " +
                          "the percentage in parentheses is the approximate spread relative to the summed QPS.");
            md.AppendLine("Gaps smaller than the spread are not treated as differences. Data from a single " +
                          $"independent process with {m.RunsLabel} runs per tier; compare only within the same machine and run.");
            md.AppendLine();
        }

        // Always present, even when every count is 0: "no failures" is a finding, and
        // the reader should not have to infer it from 33 empty cells.
        {
            long totalFailures = m.Failures.Sum();
            long totalCalls = m.Calls.Sum();
            int failureTiers = m.Failures.Count(v => v > 0);
            int worst = 0;
            for (int i = 1; i < m.Count; i++)
                if (m.Failures[i] > m.Failures[worst]) worst = i;
            string rate = totalCalls > 0
                ? (totalFailures * 100.0 / totalCalls).ToString("F4", Fmt) + "%"
                : "—";
            md.AppendLine("## Failures");
            md.AppendLine();
            md.AppendLine("| Metric | Value |");
            md.AppendLine("|---|---:|");
            md.AppendLine($"| Total failures | {totalFailures.ToString("N0", Fmt)} |");
            md.AppendLine($"| Tiers with failures | {failureTiers.ToString(Fmt)} of {m.Count.ToString(Fmt)} |");
            md.AppendLine($"| Max in one tier | {m.Failures[worst].ToString("N0", Fmt)} (tier {m.TierOf[worst]}) |");
            md.AppendLine($"| Total calls | {totalCalls.ToString("N0", Fmt)} |");
            md.AppendLine($"| Runs per tier | {m.RunsLabel} |");
            md.AppendLine($"| Failure rate | {rate} |");
            md.AppendLine();
            md.AppendLine("Counts in this table are summed over every run of the tier, the same " +
                          "window as the summed elapsed_ns / Gen* columns; the failures figure " +
                          "shows the per-run average.");
            md.AppendLine();
        }

        // Only emitted on a genuine mismatch: a normal run needs no extra noise.
        if (m.RunCoverageNote != null)
        {
            md.AppendLine("## Run coverage");
            md.AppendLine();
            md.AppendLine("> " + m.RunCoverageNote);
            md.AppendLine();
        }

        if (cmp)
        {
            double max50 = 0, max99 = 0, sum = 0;
            int cnt = 0;
            for (int i = 0; i < m.Count; i++)
            {
                if (double.IsNaN(m.RawP50![i]) || double.IsNaN(m.RawP99![i])) continue;
                double a = Math.Abs(DeltaPct(m.P50[i], m.RawP50[i]));
                double b = Math.Abs(DeltaPct(m.P99[i], m.RawP99[i]));
                max50 = Math.Max(max50, a);
                max99 = Math.Max(max99, b);
                sum += a + b;
                cnt++;
            }
            if (cnt > 0)
            {
                md.AppendLine("## Histogram vs. raw samples");
                md.AppendLine();
                md.AppendLine("| Metric | Value |");
                md.AppendLine("|---|---:|");
                md.AppendLine($"| Comparable tiers | {cnt.ToString(Fmt)} of {m.Count.ToString(Fmt)} |");
                md.AppendLine($"| Max abs P50 delta | {max50.ToString("F3", Fmt)}% |");
                md.AppendLine($"| Max abs P99 delta | {max99.ToString("F3", Fmt)}% |");
                md.AppendLine($"| Mean abs delta | {(sum / (cnt * 2)).ToString("F3", Fmt)}% |");
                md.AppendLine();
                md.AppendLine("delta = (histogram - raw) / raw × 100; positive means the histogram reads higher. " +
                              "Raw = exact sorted-sample percentiles from the *_call.csv control.");
                md.AppendLine();
            }
        }

        md.AppendLine("## Per-tier values");        // separates the Markdown tables explicitly
        md.AppendLine();
        md.AppendLine("| tier | Runs (count) | Total calls | Total messages | Pairs (actor pairs) | Fanout (calls/pair) | Elapsed (ms) | P50 (ms) | P99 (ms) | QPS (calls/s) | QPS spread (per-run, %) | Msg/s | Gen0 | Gen1 | Gen2 | Failures |" + cmpMdHead);
        md.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|" + cmpMdRule);

        for (int i = 0; i < m.Count; i++)
        {
            long calls = m.Calls[i];                 // = Xs[i], the plotted X
            long msgs = m.Messages[i];               // = 2 * calls
            string elapsed = (m.ElapsedNs[i] / 1e6).ToString("F3", Fmt);
            string p50 = m.P50[i].ToString("F1", Fmt);
            string p99 = m.P99[i].ToString("F1", Fmt);
            var f1 = RatePairF1(m.Qps[i]);
            var n0 = RatePair(m.Qps[i]);

            string cmpSuffix = string.Empty;
            string mdCmp = string.Empty;
            if (cmp)
            {
                bool ok = !double.IsNaN(m.RawP50![i]) && !double.IsNaN(m.RawP99![i]);
                string rp50 = ok ? m.RawP50[i].ToString("F1", Fmt) : string.Empty;
                string rp99 = ok ? m.RawP99![i].ToString("F1", Fmt) : string.Empty;
                string d50 = ok ? DeltaPct(m.P50[i], m.RawP50[i]).ToString("F3", Fmt) : string.Empty;
                string d99 = ok ? DeltaPct(m.P99[i], m.RawP99![i]).ToString("F3", Fmt) : string.Empty;
                cmpSuffix = "," + string.Join(",", rp50, rp99, d50, d99);
                mdCmp = ok ? $" {rp50} | {rp99} | {d50} | {d99} |" : " — | — | — | — |";
            }

            csv.AppendLine(string.Join(",",
                m.TierOf[i].ToString(Fmt), m.Runs[i].ToString(Fmt), calls.ToString(Fmt), msgs.ToString(Fmt),
                m.ActorsOf[i].ToString(Fmt), m.FanOutOf[i].ToString(Fmt),
                elapsed, p50, p99, f1.Q, m.QpsStdDev[i].ToString("F1", Fmt), f1.M,
                m.Gen0[i].ToString(Fmt), m.Gen1[i].ToString(Fmt), m.Gen2[i].ToString(Fmt),
                m.Failures[i].ToString(Fmt)) + rowSuffix + cmpSuffix);

            md.AppendLine($"| {m.TierOf[i]} | {m.Runs[i]} | {calls.ToString("N0", Fmt)} | {msgs.ToString("N0", Fmt)} | " +
                          $"{m.ActorsOf[i]} | {m.FanOutOf[i]} | {elapsed} | {p50} | {p99} | " +
                          $"{n0.Q} | {SpreadPct(m, i).ToString("F1", Fmt)} | {n0.M} | " +
                          $"{m.Gen0[i]} | {m.Gen1[i]} | {m.Gen2[i]} | {m.Failures[i]} |" + mdCmp);
        }

        File.WriteAllText(Path.Combine(dir, stem + "_data.csv"), csv.ToString(), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(dir, stem + "_data.md"), md.ToString(), new UTF8Encoding(false));
    }

    /// <summary>Drops the XML declaration / DOCTYPE so a nested svg stays valid XML.</summary>
    private static string StripProlog(string svg)
    {
        int i = svg.IndexOf("<svg", StringComparison.OrdinalIgnoreCase);
        return i < 0 ? svg : svg.Substring(i);
    }

    /// <summary>Turns a top-level &lt;svg&gt; into a positioned nested viewport by injecting x/y
    /// right after the tag name; width/height/viewBox are kept unchanged (no scaling).</summary>
    private static string InjectXY(string svg, int x, int y)
    {
        int i = svg.IndexOf("<svg", StringComparison.OrdinalIgnoreCase);
        if (i < 0) return svg;
        // Insert right after the tag name; keep every original attribute (width/height/viewBox).
        return svg.Substring(0, i + 4) + $" x=\"{x}\" y=\"{y}\"" + svg.Substring(i + 4);
    }

    /// <summary>Namespaces every id and every reference to it, so the two panels' &lt;defs&gt;
    /// cannot shadow each other in the combined document.</summary>
    private static string PrefixIds(string svg, string prefix)
    {
        svg = Regex.Replace(svg, "id=\"([^\"]+)\"", m => $"id=\"{prefix}{m.Groups[1].Value}\"");
        svg = Regex.Replace(svg, "(url\\(#|href=\"#)", m => m.Value + prefix);
        return svg;
    }

    /// <summary>Labels the last point of every curve with its name, in the curve's own colour,
    /// on a translucent white plate so it stays readable where lines cross. Labels are fanned
    /// out vertically by series index so coincident endpoints (e.g. Gen1 and Gen2 both ending
    /// at 1) do not overwrite each other.</summary>
    private static void AddEndLabels(Plot plot, List<Series> series, bool compact)
    {
        float gap = compact ? 20f : 24f;
        float center = (series.Count - 1) / 2f;

        for (int i = 0; i < series.Count; i++)
        {
            var s = series[i];
            var pts = s.Sc.Data.GetScatterPoints();
            if (pts.Count == 0) continue;

            var last = pts[^1];
            var txt = plot.Add.Text(s.Name, last.X, last.Y);
            txt.LabelFontSize = compact ? 12 : 15;
            txt.LabelFontColor = s.Sc.Color;
            txt.LabelBold = true;
            txt.LabelBorderColor = Colors.White;
            txt.LabelBorderWidth = 3;
            txt.LabelBackgroundColor = Colors.White.WithAlpha(0.75);
            txt.LabelPadding = 4;
            txt.OffsetX = 8;
            txt.OffsetY = -18f + (i - center) * gap;
        }
    }

    /// <summary>Rate note text: always in millions above 100k so both peak rates share
    /// one unit (0.99M / 1.01M / 2.03M) and no k/M mixture appears.</summary>
    private static string Rate(double v)
        => v >= 1e5 ? (v / 1e6).ToString("0.##", Fmt) + "M" : Compact(v);

    /// <summary>Compact, invariant-culture tick text for large ranges (1,500,000 -> 1.5M).
    /// No scientific notation and no locale-dependent separators.</summary>
    private static string Compact(double v)
    {
        if (v == 0) return "0";
        double a = Math.Abs(v);
        if (a >= 1e9) return (v / 1e9).ToString("0.##", Fmt) + "B";
        if (a >= 1e6) return (v / 1e6).ToString("0.##", Fmt) + "M";
        if (a >= 1e3) return (v / 1e3).ToString("0.##", Fmt) + "k";
        return v.ToString(Fmt);
    }

    /// <summary>Rounds up to 1/2/2.5/5 × 10^n so axis tops land on readable ticks.
    /// Double-valued because the GC / failures panels now plot per-run averages;
    /// n * 10^exp >= v always holds (n >= f), so no Ceiling is needed (which would
    /// otherwise destroy the 2.5 step).</summary>
    private static double NiceCeilD(double v)
    {
        if (v <= 0) return 1;
        double exp = Math.Floor(Math.Log10(v));
        double f = v / Math.Pow(10, exp);
        double n = f <= 1 ? 1 : f <= 2 ? 2 : f <= 2.5 ? 2.5 : f <= 5 ? 5 : 10;
        return n * Math.Pow(10, exp);
    }

    private static long Lookup(Dictionary<int, MetaRow> map, int tier, Func<MetaRow, long> pick)
        => map.TryGetValue(tier, out var r) ? pick(r) : 0;

    /// <summary>Builds the OPTIONAL raw-sample control aligned to tierOf. exact percentiles
    /// come from the same OrderedUs/Percentile path used by the back-compatible raw mode,
    /// so the overlay is a true apples-to-apples comparison. Tiers absent from the results
    /// file are double.NaN and skipped by the figure. Never throws: a missing, malformed
    /// or partial call.csv is a valid "no control this run", not a failed plot.</summary>
    private static (double[] P50, double[] P99)? TryReadRawControl(string? csvPath, int[] tierOf)
    {
        if (string.IsNullOrWhiteSpace(csvPath) || !File.Exists(csvPath)) return null;
        List<Sample> rows;
        try { rows = Read(csvPath!); }
        catch { return null; }                       // col["tier"] etc. may be absent
        if (rows.Count == 0) return null;

        var groups = rows.GroupBy(r => r.Tier).ToDictionary(g => g.Key, g => g);
        var p50 = new double[tierOf.Length];
        var p99 = new double[tierOf.Length];
        int usable = 0;
        for (int i = 0; i < tierOf.Length; i++)
        {
            if (!groups.TryGetValue(tierOf[i], out var g))
            {
                p50[i] = double.NaN; p99[i] = double.NaN;
                continue;
            }
            double[] sorted = OrderedUs(g);
            p50[i] = Percentile(sorted, 0.50);
            p99[i] = Percentile(sorted, 0.99);
            if (!double.IsNaN(p50[i]) && !double.IsNaN(p99[i])) usable++;
        }
        return usable > 0 ? (p50, p99) : null;
    }

    /// <summary>Number of tiers where both the histogram and the raw control have values.</summary>
    private static int CountComparable(Model m)
    {
        if (!m.HasComparison) return 0;
        int n = 0;
        for (int i = 0; i < m.Count; i++)
            if (!double.IsNaN(m.RawP50![i]) && !double.IsNaN(m.RawP99![i])) n++;
        return n;
    }

    private static List<Sample> Read(string path)
    {
        var list = new List<Sample>();
        using var reader = new StreamReader(path, new UTF8Encoding(false));
        string? header = reader.ReadLine();
        if (header == null)
        {
            return list;
        }

        var col = header.Split(',').Select((n, i) => (n.Trim(), i))
                        .ToDictionary(x => x.Item1, x => x.Item2, StringComparer.OrdinalIgnoreCase);
        int cTier = col["tier"], cCost = col["cost_ns"];
        int maxCol = Math.Max(cTier, cCost);

        while (reader.ReadLine() is { } line)
        {
            if (line.Length == 0) continue;
            var f = line.Split(',');
            if (f.Length <= maxCol) continue;
            if (!long.TryParse(f[cCost], NumberStyles.Integer, Fmt, out long ns) || ns <= 0) continue;
            if (!int.TryParse(f[cTier], NumberStyles.Integer, Fmt, out int tier)) continue;

            list.Add(new Sample(tier, ns / 1000.0 / 1000.0));   // ns -> ms
        }
        return list;
    }

    private static Dictionary<int, MetaRow> ReadMeta(string? metaPath, out Dictionary<int, List<double>> perRunQps)
    {
        var map = new Dictionary<int, MetaRow>();
        perRunQps = new Dictionary<int, List<double>>();
        if (string.IsNullOrWhiteSpace(metaPath) || !File.Exists(metaPath)) return map;

        using var reader = new StreamReader(metaPath, new UTF8Encoding(false));
        string? header = reader.ReadLine();
        if (header == null) return map;

        var col = header.Split(',').Select((n, i) => (n.Trim().Trim('\r'), i))
                        .ToDictionary(x => x.Item1, x => x.Item2, StringComparer.OrdinalIgnoreCase);
        if (!col.ContainsKey("tier")) return map;
        int cTier = col["tier"];

        // Every column is optional except tier; a missing one simply reads as 0.
        // This keeps old meta files (tier + gen* + elapsed_ns) readable.
        int Idx(string name) => col.TryGetValue(name, out int i) ? i : -1;
        int cRun = Idx("run");   // present => one row per (tier, run); additive columns are summed
        int cActors = Idx("actorcount"), cFan = Idx("fanout"), cCalls = Idx("calls"),
            cMessages = Idx("messages"), cElapsed = Idx("elapsed_ns"),
            cGen0 = Idx("gen0"), cGen1 = Idx("gen1"), cGen2 = Idx("gen2"),
            cFailures = Idx("failures");

        while (reader.ReadLine() is { } line)
        {
            var f = line.Split(',');
            if (f.Length <= cTier) continue;                 // tolerate a trailing comma
            if (!int.TryParse(f[cTier], NumberStyles.Integer, Fmt, out int tier)) continue;

            long Val(int idx) => idx >= 0 && idx < f.Length &&
                                 long.TryParse(f[idx], NumberStyles.Integer, Fmt, out long v) ? v : 0;
            int IntVal(int idx) => idx >= 0 && idx < f.Length &&
                                   int.TryParse(f[idx], NumberStyles.Integer, Fmt, out int v) ? v : 0;

            var row = new MetaRow(
                tier,
                IntVal(cActors), IntVal(cFan),
                Val(cCalls), Val(cMessages), Val(cElapsed),
                Val(cGen0), Val(cGen1), Val(cGen2), Val(cFailures),
                1);                        // row count, NOT the run id

            if (cRun >= 0 && row.ElapsedNs > 0 && row.Calls > 0)
            {
                if (!perRunQps.TryGetValue(tier, out var rates))
                {
                    rates = new List<double>();
                    perRunQps[tier] = rates;
                }
                rates.Add(row.Calls / (row.ElapsedNs / 1e9));
            }

            // Bucket counts in the histogram CSV are merged per tier, so the load,
            // elapsed and GC columns must be summed the same way. calls/messages/
            // elapsed_ns are summed (=> Σcalls/Σelapsed_ns, the wall-clock throughput),
            // Gen* deltas and failures are event counts, actorcount/fanout are whole-run
            // constants taken from the first row. Without a "run" column the old
            // last-row-wins behaviour is kept for legacy tier files.
            if (cRun >= 0 && map.TryGetValue(tier, out var prev))
                map[tier] = new MetaRow(
                    tier, prev.ActorCount, prev.FanOut,
                    prev.Calls + row.Calls, prev.Messages + row.Messages,
                    prev.ElapsedNs + row.ElapsedNs,
                    prev.Gen0 + row.Gen0, prev.Gen1 + row.Gen1, prev.Gen2 + row.Gen2,
                    prev.Failures + row.Failures, prev.Runs + row.Runs);
            else
                map[tier] = row;
        }
        return map;
    }

    /// <summary>Reads the histogram CSV written from LatencyHistogram.Serialize().
    /// Returns tier -&gt; merged bucket counts plus tier -&gt; number of rows merged;
    /// multiple "run" rows for one tier are added bucket by bucket (bucket counts are
    /// additive, percentiles are not). The row count is used only for the run-coverage
    /// cross-check against the tier file, never for computing percentiles.
    /// Accepts "cost_hist" (preferred), "cost_ns_s" and "cost_ns_buckets" as the column
    /// name; a trailing comma or an unquoted counts field is tolerated.</summary>
    private static (Dictionary<int, int[]> Buckets, Dictionary<int, int> Rows) ReadHistogram(string? path)
    {
        var map = new Dictionary<int, int[]>();
        var rows = new Dictionary<int, int>();
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return (map, rows);

        using var reader = new StreamReader(path, new UTF8Encoding(false));
        string? header = reader.ReadLine();
        if (header == null) return (map, rows);

        var names = SplitCsvLine(header).Select(s => s.Trim().Trim('\r')).ToArray();
        int cTier = Array.FindIndex(names, n => n.Equals("tier", StringComparison.OrdinalIgnoreCase));
        int cHist = Array.FindIndex(names, n =>
            n.Equals(LatencyHistogram.ColumnName, StringComparison.OrdinalIgnoreCase) ||
            n.Equals("cost_ns_s", StringComparison.OrdinalIgnoreCase) ||
            n.Equals("cost_ns_buckets", StringComparison.OrdinalIgnoreCase));
        if (cTier < 0 || cHist < 0) return (map, rows);

        while (reader.ReadLine() is { } line)
        {
            if (line.Trim().Length == 0) continue;
            var f = SplitCsvLine(line);
            if (f.Count <= cTier || f.Count <= cHist) continue;
            if (!int.TryParse(f[cTier].Trim(), NumberStyles.Integer, Fmt, out int tier)) continue;

            string[] parts = f[cHist].Split(',');
            var counts = new int[LatencyHistogram.Buckets];
            for (int k = 0; k < parts.Length && k < counts.Length; k++)
                int.TryParse(parts[k].Trim(), NumberStyles.Integer, Fmt, out counts[k]);

            if (map.TryGetValue(tier, out var dst))
            {
                for (int k = 0; k < counts.Length; k++) dst[k] += counts[k];   // merge runs
                rows[tier]++;
            }
            else
            {
                map[tier] = counts;
                rows[tier] = 1;
            }
        }
        return (map, rows);
    }

    /// <summary>Splits one CSV line, honouring a double-quoted field (bucket counts contain
    /// commas) and "" escapes. Plotter-side only: ~33 rows, so its few small allocations
    /// are irrelevant - it never runs inside a measured window.</summary>
    private static List<string> SplitCsvLine(string line)
    {
        var fields = new List<string>();
        var sb = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (quoted)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                    else quoted = false;
                }
                else sb.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { fields.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        fields.Add(sb.ToString());
        return fields;
    }

    private static double SampleStdDev(List<double> values)
    {
        if (values.Count < 2)
        {
            return 0;
        }
        double mean = 0;
        for (int i = 0; i < values.Count; i++)
        {
            mean += values[i];
        }
        mean /= values.Count;
        double sum = 0;
        for (int i = 0; i < values.Count; i++)
        {
            double d = values[i] - mean;
            sum += d * d;
        }
        return Math.Sqrt(sum / (values.Count - 1));
    }

    private static double Percentile(double[] sortedAsc, double q)
    {
        if (sortedAsc.Length == 0) return double.NaN;
        if (sortedAsc.Length == 1) return sortedAsc[0];
        double pos = q * (sortedAsc.Length - 1);
        int lo = (int)Math.Floor(pos), hi = (int)Math.Ceiling(pos);
        return lo == hi ? sortedAsc[lo]
                        : sortedAsc[lo] + (sortedAsc[hi] - sortedAsc[lo]) * (pos - lo);
    }
}
