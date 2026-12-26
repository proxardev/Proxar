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


using Proxar.AppHost;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text;

namespace Proxar.Perf;

/// <summary>
/// One reusable entry point for machine / runtime / process-startup facts that any
/// benchmark figure needs in its caption or report header.
///
/// Deliberately contains NO measurement data and NO plotting dependency: callers
/// (RttPlotter, SendBenchmarkPlotter, ...) assemble their own domain-specific part
/// of the caption. All values are read from the BCL at the moment of the call, so
/// a figure can never claim a configuration that the process did not actually have.
///
/// Usage:
///   var env = BenchmarkEnvironment.Capture();   // one call per run
///   footer = env.Caption + "  ·  " + myOwnConditions;
///   report.Append(env.ToMarkdown());
///
/// Output shape: Pairs is the single source of truth; Lines (log/report header) and
/// ToMarkdown() (a two-column Markdown table) are both derived from it, so they can
/// never disagree. A table is used for Markdown instead of a flat bullet list because
/// a "- key: value" list has no column alignment and its indentation survives poorly
/// when pasted into other documents.
/// </summary>
public static class BenchmarkEnvironment
{
    /// <summary>Immutable snapshot. Caption is a compact one-liner (legacy convenience;
    /// RttPlotter assembles its own conditions line); Pairs/Lines/MarkdownBlock carry the
    /// full detail for data tables and reports.</summary>
    public readonly record struct Snapshot(
        string OsDescription,
        string OsArchitecture,
        string ProcessArchitecture,
        int LogicalCores,
        string? Cpu,
        string? CpuId,
        string Framework,
        string ClrVersion,
        int ProcessBits,
        bool ServerGc,
        string GcLatencyMode,
        string LohCompactionMode,
        int FrameThreads,
        bool DebuggerAttached,
        int ProcessId,
        string ProcessName,
        IReadOnlyList<string> DotnetKnobs)
    {
        /// <summary>Compact one-liner for a figure footnote. Full detail stays in Pairs.</summary>
        public string Caption
        {
            get
            {
                var sb = new StringBuilder();
                sb.Append("ServerGC=").Append(ServerGc);
                sb.Append("  ·  ").Append(Framework);
                sb.Append("  ·  ").Append(OsArchitecture).Append('/').Append(ProcessArchitecture);
                sb.Append("  ·  ").Append(LogicalCores.ToString(CultureInfo.InvariantCulture)).Append(" cores");
                sb.Append("  ·  GC latency=").Append(GcLatencyMode);
                if (DebuggerAttached) sb.Append("  ·  debugger attached");
                if (DotnetKnobs.Count > 0)
                    sb.Append("  ·  ").Append(DotnetKnobs.Count.ToString(CultureInfo.InvariantCulture))
                      .Append(" DOTNET knobs");
                return sb.ToString();
            }
        }

        /// <summary>The single source of truth: ordered "key -> value" facts. Both Lines and
        /// ToMarkdown() render from this, so a new field only ever has to be added once.</summary>
        public IReadOnlyList<KeyValuePair<string, string>> Pairs
        {
            get
            {
                var p = new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("OS", OsDescription),
                    new KeyValuePair<string, string>("OS arch", OsArchitecture),
                    new KeyValuePair<string, string>("Process arch", ProcessArchitecture),
                    new KeyValuePair<string, string>("Logical cores", LogicalCores.ToString(CultureInfo.InvariantCulture)),
                    new KeyValuePair<string, string>("CPU", Cpu ?? "unknown"),
                    new KeyValuePair<string, string>("CPUID signature", CpuId ?? "unknown"),
                    new KeyValuePair<string, string>("Framework", Framework),
                    new KeyValuePair<string, string>("CLR version", ClrVersion),
                    new KeyValuePair<string, string>("Process bits", ProcessBits.ToString(CultureInfo.InvariantCulture)),
                    new KeyValuePair<string, string>("ServerGC", ServerGc.ToString()),
                    new KeyValuePair<string, string>("GC latency mode", GcLatencyMode),
                    new KeyValuePair<string, string>("LOH compaction mode", LohCompactionMode),
                    new KeyValuePair<string, string>("FrameThreads", FrameThreads.ToString(CultureInfo.InvariantCulture)),
                    new KeyValuePair<string, string>("Debugger attached", DebuggerAttached.ToString()),
                    new KeyValuePair<string, string>("Process", $"{ProcessName} (pid {ProcessId.ToString(CultureInfo.InvariantCulture)})"),
                };
                if (DotnetKnobs.Count == 0)
                    p.Add(new KeyValuePair<string, string>("DOTNET_* environment knobs", "(none)"));
                else
                    foreach (var k in DotnetKnobs)
                        p.Add(new KeyValuePair<string, string>("DOTNET_* knob", k));
                return p;
            }
        }

        /// <summary>Every collected fact as "key: value" lines, ready for a log or report header.</summary>
        public IReadOnlyList<string> Lines
        {
            get
            {
                var pairs = Pairs;
                var lines = new List<string>(pairs.Count);
                foreach (var p in pairs) lines.Add($"{p.Key}: {p.Value}");
                return lines;
            }
        }

        /// <summary>Ready-made Markdown section for a data table or benchmark report.
        /// Two-column table: fixed indentation, aligned values, no bullet-list drift.</summary>
        public string ToMarkdown()
        {
            var sb = new StringBuilder();
            sb.AppendLine("## Environment");
            sb.AppendLine();
            sb.AppendLine("| Property | Value |");
            sb.AppendLine("|---|---|");
            foreach (var p in Pairs)
                sb.Append("| ").Append(EscapeCell(p.Key))
                  .Append(" | ").Append(EscapeCell(p.Value)).AppendLine(" |");
            return sb.ToString();
        }

        /// <summary>Markdown table cells must not contain raw pipes or line breaks.</summary>
        private static string EscapeCell(string s)
            => s.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
    }

    /// <summary>The single collection function. Nothing here is hardcoded and nothing is
    /// invented: every field comes from the BCL, so a machine/runtime change is reflected
    /// automatically in every figure that uses this helper.</summary>
    public static Snapshot Capture()
    {
        ThreadPool.GetMinThreads(out int minWorker, out int minIo);
        ThreadPool.GetMaxThreads(out int maxWorker, out int maxIo);
        var threads = ProxarHost.Instance.ThreadCount;
        var (cpuBrand, cpuSignature) = ReadCpu();

        string processName = "unknown";
        try { using var proc = Process.GetCurrentProcess(); processName = proc.ProcessName; }
        catch { /* a restricted host may refuse; never fail a benchmark over a caption */ }

        return new Snapshot(
            OsDescription: RuntimeInformation.OSDescription.Trim(),
            OsArchitecture: RuntimeInformation.OSArchitecture.ToString(),
            ProcessArchitecture: RuntimeInformation.ProcessArchitecture.ToString(),
            LogicalCores: Environment.ProcessorCount,
            Cpu: cpuBrand,
            CpuId: cpuSignature,
            Framework: RuntimeInformation.FrameworkDescription,
            ClrVersion: Environment.Version.ToString(),
            ProcessBits: IntPtr.Size * 8,
            ServerGc: GCSettings.IsServerGC,
            GcLatencyMode: GCSettings.LatencyMode.ToString(),
            LohCompactionMode: GCSettings.LargeObjectHeapCompactionMode.ToString(),
            FrameThreads: threads,
            DebuggerAttached: Debugger.IsAttached,
            ProcessId: Environment.ProcessId,
            ProcessName: processName,
            DotnetKnobs: ReadDotnetKnobs());
    }

    /// <summary>Returns (brand name, CPUID signature) - two DIFFERENT things.
    /// "PROCESSOR_IDENTIFIER" on Windows is CPUID leaf 1 (Family/Model/Stepping), which
    /// cannot distinguish i5 / i7 / i9; the market name lives in the CPUID brand string,
    /// cached by the kernel in the registry. On Linux /proc/cpuinfo carries both.
    /// BCL has no cross-platform CPU-name API, so this stays best-effort and never throws;
    /// null means "not available" and is reported as "unknown".</summary>
    private static (string? Brand, string? Signature) ReadCpu()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return (NullIfBlank(ReadWindowsCpuBrand()),
                        NullIfBlank(Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")));
            }

            if (OperatingSystem.IsLinux() && File.Exists("/proc/cpuinfo"))
            {
                string? brand = null, family = null, model = null, stepping = null, vendor = null;
                foreach (var line in File.ReadLines("/proc/cpuinfo"))
                {
                    int colon = line.IndexOf(':');
                    if (colon < 0) continue;
                    string key = line.Substring(0, colon).Trim();
                    string val = NullIfBlank(line.Substring(colon + 1)) ?? string.Empty;
                    if (key.Equals("model name", StringComparison.OrdinalIgnoreCase)) brand ??= val;
                    else if (key.Equals("cpu family", StringComparison.OrdinalIgnoreCase)) family ??= val;
                    else if (key.Equals("model", StringComparison.OrdinalIgnoreCase)) model ??= val;
                    else if (key.Equals("stepping", StringComparison.OrdinalIgnoreCase)) stepping ??= val;
                    else if (key.Equals("vendor_id", StringComparison.OrdinalIgnoreCase)) vendor ??= val;
                }
                string sig = $"Family {family} Model {model} Stepping {stepping}, {vendor}";
                return (NullIfBlank(brand), NullIfBlank(sig));
            }
        }
        catch { /* best effort only */ }
        return (null, null);
    }

    /// <summary>Windows caches the CPUID brand string (extended leaves 0x80000002..04) here
    /// at boot. Fully qualified so no extra using is needed; IsWindows() guard keeps the
    /// platform-compat analyzer quiet. Registry is in the net8.0 shared framework.</summary>
    private static string? ReadWindowsCpuBrand()
    {
        if (!OperatingSystem.IsWindows()) return null;
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            return NullIfBlank(key?.GetValue("ProcessorNameString") as string);
        }
        catch { return null; }
    }

    /// <summary>Env vars are the only externally visible record of startup knobs
    /// (runtimeconfig.json values are not readable back through the BCL). Enumerate
    /// actual DOTNET_* variables rather than a hardcoded allow-list, so a future
    /// switch is picked up automatically.</summary>
    private static IReadOnlyList<string> ReadDotnetKnobs()
    {
        var knobs = new List<string>();
        try
        {
            foreach (DictionaryEntry e in Environment.GetEnvironmentVariables())
            {
                string key = e.Key?.ToString() ?? string.Empty;
                if (key.StartsWith("DOTNET_", StringComparison.OrdinalIgnoreCase))
                    knobs.Add($"{key}={e.Value}");
            }
        }
        catch { /* best effort only */ }
        knobs.Sort(StringComparer.OrdinalIgnoreCase);
        return knobs;
    }

    private static string? NullIfBlank(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
}
