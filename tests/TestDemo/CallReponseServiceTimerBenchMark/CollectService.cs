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


using Proxar.ServiceCore;
using Proxar.Timer;

namespace Test;

using Proxar.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class CollectService : ServiceBase
{
    private List<long> costs = new List<long>(1000000);

    [ServiceMethod]
    private void AddCost(List<long> costs)
    {
        if (costs != null && costs.Count > 0)
        {
            this.costs.AddRange(costs);
        }
    }

    [ServiceMethod]
    private async ZFTask Loop()
    {
        for (; ; )
        {
            // 等待 3 秒
            await TimerActorSingleton.Current.Delay(1000 * 3);

            try
            {
                // 1. 交换引用（Snapshot）：把当前累积的 list 拿走，换上一个新的空 list
                // 这样在后续 Sort 和计算期间，新来的 AddResponseCost 会写入新 list，互不干扰，零数据丢失
                var snapshot = costs;

                if (snapshot.Count == 0)
                {
                    // Console.WriteLine("[CollectService] 过去 3 秒内无请求数据。");
                    continue;
                }

                // 2. 排序（计算百分位数的必要前提）
                snapshot.Sort();

                // 3. 计算各项指标
                int count = snapshot.Count;
                var p50 = GetPercentile(snapshot, 0.50);
                var p90 = GetPercentile(snapshot, 0.90);
                var p95 = GetPercentile(snapshot, 0.95);
                var p99 = GetPercentile(snapshot, 0.99);

                // 可选：计算最大值和平均值
                var max = snapshot[count - 1];
                double avg = snapshot.Average();

                // 4. 输出或上报监控
                Console.WriteLine($"[Latency Report] Count: {count} | " +
                                  $"P50: {p50}ms | P90: {p90}ms | P95: {p95}ms | P99: {p99}ms | " +
                                  $"Max: {max}ms | Avg: {avg:F2}ms");

            }
            catch (Exception ex)
            {
                Console.WriteLine($"[CollectService] 统计耗时发生异常: {ex.Message}");
            }
            finally
            {
                costs.Clear();
            }
        }
    }

    /// <summary>
    /// 计算百分位数 (Nearest Rank 方法)
    /// </summary>
    /// <param name="sortedList">已排序的列表</param>
    /// <param name="percentile">百分位 (0.0 ~ 1.0)</param>
    private long GetPercentile(List<long> sortedList, double percentile)
    {
        if (sortedList.Count == 0) return 0;

        // 计算索引：向上取整后减 1。例如 100 个数据，P99 -> ceil(99) - 1 = 98 (即第99个元素)
        int index = (int)Math.Ceiling(percentile * sortedList.Count) - 1;

        // 边界保护
        if (index < 0) index = 0;
        if (index >= sortedList.Count) index = sortedList.Count - 1;

        return sortedList[index];
    }
}