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
using Proxar.ServiceCore;
using Proxar.Tasks;
using Proxar.Timer;
using System.Diagnostics;

namespace Proxar.Perf;

/// <summary>
/// 控制 actor：逐档推进 ISweepAxis。每档的流程是
///   建 actorCount 个被测 actor + actorCount 个发压 actor
///   → 预热 WarmupRounds 轮（不计入结果）→ 采样 Rounds 轮，每轮收齐全部回执并写一行 CSV
///   → 拆档，进入下一档。
///
/// 每轮不做任何限时：一轮 = 每个 actor 各发 Rounds × fanOut 个包并等回包，跑完就收。
/// 全部等待都在 actor 内用 ZFTask / TimerActorSingleton.Delay，没有 Task.Delay。
/// </summary>
public partial class HostService : ServiceBase
{
    private BenchConfig _cfg = new();
    private ISweepAxis _axis = null!;

    // barrier 状态：一轮内等待哪些 actor 回执
    private readonly Dictionary<long, ResultRecord> data = new();
    private int completeDataCount = 0;
    private ZFTask _roundCompleted = null!;

    private MetaData metaData;

    [ServiceMethod]
    [ServiceMethodAction(true)]
    private void Configure(HostArg arg)
    {
        _cfg = arg.Config;
        _axis = arg.Axis;
        metaData = new MetaData()
        {
            PayloadKind = _cfg.PayloadBytes == 0 ? PayloadKind.StringInterned : PayloadKind.bytes,
            SerializeKind = _cfg.PayloadBytes == 0 ? SerializeKind.NoSerialized : SerializeKind.Serialized,
            PayloadBytes = _cfg.PayloadBytes
        };

        InitActor();

    }
    static IEnumerable<T> ToEnumerable<T>(IEnumerator<T> iter)
    {
        while (iter.MoveNext())
        {
            yield return iter.Current;
        }
    }
    public async ZFTask WarmUp()
    {
        Console.WriteLine($"开始预热");
        this.isWarmUp = true;
        var fanOuts = _axis.GetFanOuts();
        var actorCounts = _axis.GetActorCounts();
        var actorCount = ToEnumerable(_axis.GetActorCounts()).Max();
        var FanOut = ToEnumerable(_axis.GetFanOuts()).Max();
        for (int i = 0; i < 3; i++)
        {
            await RunTier(i + 1, 0, FanOut, actorCount, null);
        }

        Console.WriteLine($"预热结束\n\n\n\n");
        //await TimerActorSingleton.Current.Delay(1000 * 5);
        this.isWarmUp = false;
    }

    private string GetOutputFilePrefix()
    {
        var f = $"fanout_rtt_{metaData.PayloadKind}_{_cfg.PayloadBytes}_payload_{metaData.SerializeKind}";
        return f;
    }

    [ServiceMethod]
    public async ZFTask Run()
    {
        await WarmUp();

        var fanOuts = _axis.GetFanOuts();
        var actorCounts = _axis.GetActorCounts();
        int tier = 0;


        var prefix = GetOutputFilePrefix();
        var resultPath = ResultPaths.Make(prefix);
        using (var w = new ResultWriter(resultPath))
        {

            while (fanOuts.MoveNext() && actorCounts.MoveNext())
            {
                int x = fanOuts.Current;
                int n = actorCounts.Current;
                await RunTier(tier++, x, n, w);
            }

            WriteMetaData(w);
        }
        RttPlotter.Plot(RunHelper.DetailCallData ? resultPath.Call : null, resultPath.Tier, resultPath.Meta, resultPath.Stem, resultPath.Hist);

        Console.WriteLine($"全部档位完成");

        Console.WriteLine($"exit test");
        ProxarHost.Instance.Exit();
    }

    private void WriteMetaData(ResultWriter writer)
    {

        writer.MetaDataWriter.WriteTier(ref metaData);
    }

    private void InitActor()
    {
        var fanOuts = _axis.GetFanOuts();
        var actorCounts = _axis.GetActorCounts();
        var maxActor = 0;
        var maxFanOut = 0;
        while (fanOuts.MoveNext() && actorCounts.MoveNext())
        {
            maxFanOut = Math.Max(maxFanOut, fanOuts.Current);
            maxActor = Math.Max(maxActor, actorCounts.Current);
        }

        data.EnsureCapacity(maxActor);

        EchoIds = new List<long>(maxActor);
        EchoServiceProxies = new List<EchoServiceProxyClass>();
        for (int i = 0; i < maxActor; i++)
        {
            var id = Service.CreateService<EchoService>();
            EchoIds.Add(id);
            EchoServiceProxies.Add(Service.GetServiceProxy<EchoServiceProxyClass>(id));
        }


        RequesterIds = new List<long>(maxActor);
        RequesterProxies = new List<RequesterServiceProxyClass>();
        for (int i = 0; i < maxActor; i++)
        {
            var id = Service.CreateService<RequesterService>();
            RequesterIds.Add(id);
            RequesterProxies.Add(Service.GetServiceProxy<RequesterServiceProxyClass>(id));
        }

        var initArg = new InitArg
        {
            ControllerId = this.GetServiceId(),
            PayloadBytes = null!,
            Targets = EchoServiceProxies,
            MaxRecordSize = maxFanOut,
        };

        if (_cfg.PayloadBytes != 0)
        {
            initArg.PayloadBytes = new byte[_cfg.PayloadBytes];
        }

        for (int i = 0; i < RequesterProxies.Count; i++)
        {
            RequesterProxies[i].Raw.Init(initArg);
        }
    }

    private List<long> RequesterIds = null!;
    private List<RequesterServiceProxyClass> RequesterProxies = null!;
    private List<EchoServiceProxyClass> EchoServiceProxies = null!;
    private List<long> EchoIds = null!;

    private bool isWarmUp = false;

    private async ZFTask RunTier(int tier, int fanOut, int actorCount, ResultWriter? w)
    {
        for (int i = 0; i < 3; i++)
        {
            await this.RunTier(tier, i + 1, fanOut, actorCount, w);
        }
    }

    private async ZFTask RunTier(int tier, int run, int fanOut, int actorCount, ResultWriter? w)
    {
        data.Clear();

        // 一轮的消息总数 = actor 数 × 每个 actor 每轮的循环次数 × 每轮发给几个 actor。
        // 这就是横轴：所有档位共用一个口径，改 rounds / actors / fanOut 都落在同一条轴上。
        long totalMessages = (long)actorCount * fanOut * 2;


        Console.WriteLine($"档位 {tier}, 次数 {run}: actors={actorCount} fanOut={fanOut} " +
                          $"payload={_cfg.PayloadBytes}B 消息总数={totalMessages}");

        var gcStart = GcSnapshot.Capture();

        long tierStart = Stopwatch.GetTimestamp();


        // 控制 actor 从这里开始发 BeginRound，到收齐全部 RoundDone 为止：这就是该轮耗时
        await BeginAndAwaitRound(actorCount, new RoundArg
        {
            FanOut = fanOut,
            TargetCount = actorCount,
        });

        var tierEnd = Stopwatch.GetTimestamp();
        var elapsedNs = RunHelper.ElapsedNanoseconds(tierStart, tierEnd);

        var gcDiff = GcSnapshot.Diff(gcStart);


        Console.WriteLine($"档位 {tier} 次数 {run} 完成：总耗时 {ElapsedUs(tierStart) / 1000.0:F0}ms，" +
                          $"actor acount {actorCount * 2} , 消息总数 {totalMessages}");

        if (!isWarmUp)
        {
            WriteResultData(tier, run, fanOut, actorCount, w, ref gcDiff);
        }
        data.Clear();

        await TimerActorSingleton.Current.Delay(1000 * 1);
    }

    private void WriteResultData(int tier, int run, int fanOut, int actorCount, ResultWriter? w, ref GcDiff gcDiff)
    {
        long totalMessages = (long)actorCount * fanOut * 2;
        if (RunHelper.DetailCallData)
        {
            var callData = new CallData
            {
                Tier = tier,
                resultRecords = data.Values
            };
            w?.CallDataWriter.WriteTier(ref callData);

        }
        var callHistData = new CallHistData
        {
            Tier = tier,
            Run = run,
            Counts = LatencyHistogram.Build(data.Values)
        };
        w?.CallHistDataWriter.WriteTier(ref callHistData);

        var startTimestamp = data.Values.Min(x => x.StartTimestamp);
        var endTimestamp = data.Values.Max(x => x.EndTimestamp);
        var elapsedNs = RunHelper.TimestampDeltaToNanoseconds(endTimestamp - startTimestamp);
        var tierData = new TierData()
        {
            Tier = tier,
            Run = run,
            ActorCount = actorCount,
            Fanout = fanOut,
            Calls = actorCount * fanOut,
            Messages = totalMessages,
            ElapsedNs = elapsedNs,
            gcDiff = gcDiff,
            Failures = data.Values.Sum(x => x._failures),
        };
        w?.TierDataWriter.WriteTier(ref tierData);
    }

    private static long ElapsedUs(long startTimestamp) =>
        (Stopwatch.GetTimestamp() - startTimestamp) * 1_000_000 / Stopwatch.Frequency;


    private async ZFTask BeginAndAwaitRound(int actorCount, RoundArg arg)
    {
        _roundCompleted = new ZFTask();
        completeDataCount = actorCount;

        for (int i = 0; i < actorCount; i++)
        {
            RequesterProxies[i].BeginRound(arg);
        }
        await _roundCompleted;
    }

    [ServiceMethod]
    [ServiceMethodAction(true)]
    private void RoundDone(long requesterId, ResultRecord resultRecord)
    {
        data[requesterId] = resultRecord;
        if (data.Count >= completeDataCount)
        {
            _roundCompleted?.SetResult();
        }
    }

}
