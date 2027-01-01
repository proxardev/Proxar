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


using Proxar.Perf;
using System.Globalization;

namespace Test;

internal sealed class Options
{
    public string Scenario { get; private set; } = "fanout";
    public string RunId { get; private set; } = "run";
    public int PayloadBytes { get; private set; } = 0;
    public int ThreadCount { get; private set; }
    public int Actors { get; private set; } = 1000;
    public int FanOut { get; private set; } = 1;
    public int Fator { get; private set; } = 1;
    public List<int>? FanOutList { get; private set; }
    public List<int>? ActorList { get; private set; }

    // 等差扇出轴（自动生成 FanOutList）。null = 未指定。
    // start 省略时以 FanOut 为起点；step 与 tiers 必须成对出现。
    public int? FanOutStart { get; private set; }
    public int? FanOutStep { get; private set; }
    public int? FanOutTiers { get; private set; }
    public int TierRuns { get; private set; } = 10;

    public static Options Instance = null!;

    public static Options Parse(string[] args)
    {
        var o = Instance = new Options();
        foreach (string raw in args)
        {
            string a = raw.Trim();
            if (a.Length == 0) continue;
            if (!a.StartsWith("--", StringComparison.Ordinal))
            {
                Console.WriteLine($"[warn] 忽略非 -- 参数 {a}");
                continue;
            }
            a = a[2..];
            if (a.Length == 0) continue;

            int eq = a.IndexOf('=');
            string key = eq < 0 ? a : a[..eq];
            string val = eq < 0 ? "1" : a[(eq + 1)..];
            /*
             --scenario=fanout --actors=1000 --fanouts=2,4,6,8,10
             --fanout-start=2000 --fanout-step=2000 --fanout-tiers=33
             */
            switch (key)
            {
                case "scenario": o.Scenario = val; break;
                case "payload": o.PayloadBytes = int.Parse(val, CultureInfo.InvariantCulture); break;
                case "actors": o.Actors = int.Parse(val, CultureInfo.InvariantCulture); break;
                case "fanout": o.FanOut = int.Parse(val, CultureInfo.InvariantCulture); break;
                case "tier-runs": o.TierRuns = int.Parse(val, CultureInfo.InvariantCulture); break;
                case "fanout-start": o.FanOutStart = int.Parse(val, CultureInfo.InvariantCulture); break;
                case "fanout-step": o.FanOutStep = int.Parse(val, CultureInfo.InvariantCulture); break;
                case "fanout-tiers": o.FanOutTiers = int.Parse(val, CultureInfo.InvariantCulture); break;
                case "fanout-factor":
                case "fator": o.Fator = int.Parse(val, CultureInfo.InvariantCulture); break;
                case "fanouts": o.FanOutList = Ints(val); break;
                case "actor-list": o.ActorList = Ints(val); break;
                default:
                    Console.WriteLine($"[warn] 未知参数 {key}，已忽略");
                    break;
            }
        }

        // 显式 --fanouts 优先；否则只要出现任一等差参数就自动生成。
        if (o.FanOutStart.HasValue || o.FanOutStep.HasValue || o.FanOutTiers.HasValue)
        {
            if (o.FanOutList is not null)
                Console.WriteLine("[warn] 已指定 --fanouts，忽略 --fanout-start / --fanout-step / --fanout-tiers");
            else
                o.FanOutList = GenerateFanOutList(o);
        }

        // 扇出轴在 Parse 结束时一次性定型：FanOutList 属性即最终交给 ListAxis 的值。
        // Fator 也在这里应用（原来在 BuildAxis 里做），这样读属性的地方看到的不是"未缩放的原始列"。
        o.FanOutList ??= new List<int> { 2, 4, 6, 8, 10 };
        if (o.Fator != 1)
        {
            var scaled = new List<int>(o.FanOutList.Count);
            foreach (int x in o.FanOutList)
            {
                long v = (long)x * o.Fator;
                if (v < 1 || v > int.MaxValue)
                    throw new ArgumentOutOfRangeException(nameof(o.Fator), $"扇出 {x} × --fanout-factor {o.Fator} = {v} 超出有效范围");
                scaled.Add((int)v);
            }
            o.FanOutList = scaled;
        }

        return o;
    }

    /// <summary>生成等间隔递增的扇出轴：start, start+step, ..., start+(tiers-1)*step。</summary>
    private static List<int> GenerateFanOutList(Options o)
    {
        if (!o.FanOutStep.HasValue || !o.FanOutTiers.HasValue)
            throw new ArgumentException("--fanout-step 与 --fanout-tiers 必须同时指定（--fanout-start 可省略，默认取 --fanout）");

        int start = o.FanOutStart ?? o.FanOut;
        int step = o.FanOutStep.Value;
        int tiers = o.FanOutTiers.Value;

        if (start < 1) throw new ArgumentOutOfRangeException(nameof(o.FanOutStart), "--fanout-start 必须 >= 1");
        if (step < 1) throw new ArgumentOutOfRangeException(nameof(o.FanOutStep), "--fanout-step 必须 >= 1（等间隔递增）");
        if (tiers < 1) throw new ArgumentOutOfRangeException(nameof(o.FanOutTiers), "--fanout-tiers 必须 >= 1");

        long last = (long)start + (long)(tiers - 1) * step;
        if (last > int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(o.FanOutTiers), $"末档扇出 {last} 超出 int 范围，请减小 --fanout-step 或 --fanout-tiers");

        var list = new List<int>(tiers);
        for (int i = 0; i < tiers; i++) list.Add((int)((long)start + (long)i * step));
        return list;
    }

    private static List<int> Ints(string s)
    {
        var list = new List<int>();
        foreach (string part in s.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            list.Add(int.Parse(part.Trim(), CultureInfo.InvariantCulture));
        }

        return list;
    }

    public ISweepAxis BuildAxis()
    {
        switch (Scenario)
        {
            case "fanout":
                // FanOutList 已在 Parse 中定型（显式 --fanouts / 等差自动生成 / 默认值），
                // 并已应用 Fator；这里只补齐 actor 列并组装轴对象，不再二次缩放。
                var fanOutList = FanOutList!;
                var actorList = Fill(Actors, fanOutList.Count);
                return new ListAxis("fanout", fanOutList, actorList, TierRuns);

            case "scale":
                // 规模图：固定 fan-out，actor 数量递增
                return new ListAxis(
                    "actor-scale",
                    Fill(FanOut, (ActorList ?? new List<int> { 1000, 5000, 10000, 20000 }).Count),
                    ActorList ?? new List<int> { 1000, 5000, 10000, 20000 }, TierRuns);

            //case "payload":
            //    // 负载图：由 PayloadSweepHost 处理，这里退化为单档
            //    return new FixedAxis("payload", FanOut);

            default:
                throw new ArgumentException($"未知 scenario: {Scenario}");
        }
    }

    private static List<int> Fill(int value, int count)
    {
        var list = new List<int>(count);
        for (int i = 0; i < count; i++) list.Add(value);
        return list;
    }
}
