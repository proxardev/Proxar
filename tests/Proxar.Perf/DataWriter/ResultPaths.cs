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

namespace Proxar.Perf;

/// <summary>一次测试的全部产物路径，由同一个时间戳派生。</summary>
public sealed class ResultPaths
{
    // 不带扩展名！所有文件都从 Stem + 后缀派生
    public string Stem { get; }

    public string Call => Stem + "_call.csv";
    public string Tier => Stem + "_tier.csv";
    public string Meta => Stem + "_meta.csv";
    public string Hist => Stem + "_hist.csv";

    // 绘图侧产物直接在这里拼，不用再算一次时间戳
    public string DataCsv => Stem + "_data.csv";
    public string DataMd => Stem + "_data.md";
    public string CombinedSvg => Stem + ".svg";
    public string LatencySvg => Stem + "_latency.svg";
    public string GcSvg => Stem + "_gc.svg";
    public string ThroughputSvg => Stem + "_throughput.svg";

    private ResultPaths(string stem) => Stem = stem;

    public static ResultPaths Make(string prefix)
    {
        string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
        string root = Environment.GetEnvironmentVariable("PROXAR_RESULT_ROOT") ?? Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "ResultData");
        string dir = Path.Combine(root, $"{stamp}_{prefix}");
        Directory.CreateDirectory(dir);
        return new ResultPaths(Path.Combine(dir, $"{prefix}_{stamp}"));
    }
}