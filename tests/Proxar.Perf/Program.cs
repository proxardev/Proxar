// Copyright 2026 Proxar
// SPDX-License-Identifier: Apache-2.0

using Proxar.AppHost;
using Proxar.Perf;
using Proxar.ServiceCore;
using System.Globalization;

namespace Test;

internal static class Program
{
    public static void ErrorHandle(Exception e, string message)
    {
        Console.WriteLine($"发生异常");
        throw e;
    }

    private static void Main(string[] args)
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;

        var options = Options.Parse(args);

        AppHostBuilder.Instance
            .SetCommandLineArgs(["--WorkerId=1"])
            .ConfigureLogger(x =>
            {
                x.SetErrorAction(ErrorHandle);
            })
            .ConfigureService(s =>
            {
                // 线程数即框架 Frame Worker 数；不给定时，用框架的默认行为
                if (options.ThreadCount > 0) s.UseThreadCount(options.ThreadCount);
            })
            .ConfigureDefaultServiceGroup(hostCluster =>
            {
                hostCluster.AddServiceGroupStartAction(async _ =>
                {
                    var cfg = new BenchConfig
                    {
                        PayloadBytes = options.PayloadBytes,
                    };

                    var axis = options.BuildAxis();
                    var hostId = Service.CreateService<HostService>();

                    Service.GetServiceProxy<HostServiceProxy>(hostId).Raw.Configure(new HostArg
                    {
                        Config = cfg,
                        Axis = axis,
                    });

                    Service.GetServiceProxy<HostServiceProxy>(hostId).Run();

                });
            })
            .Build();
    }
}


/// <summary>
/// 列表轴：fan-out 与 actor 数量一一对应推进。
/// 传 [1,2,3,4,5] + [1000,1000,...] 即"固定 1000 actor，x 递增"；
/// 传 [1,1,1] + [1000,5000,10000] 即"固定 fan-out，规模递增"。
/// </summary>
public sealed class ListAxis : ISweepAxis
{
    private readonly IReadOnlyList<int> _fanOuts;
    private readonly IReadOnlyList<int> _actorCounts;
    private int tierRuns = 0;

    public int TierRuns => tierRuns;

    public ListAxis(string name, IReadOnlyList<int> fanOuts, IReadOnlyList<int> actorCounts, int tierRuns)
    {
        if (fanOuts.Count == 0)
        {
            throw new ArgumentException("fanOuts 不能为空", nameof(fanOuts));
        }
        if (actorCounts.Count != fanOuts.Count)
        {
            throw new ArgumentException("actorCounts 与 fanOuts 长度必须一致", nameof(actorCounts));
        }
        if (tierRuns <= 0)
        {
            throw new ArgumentException("tierRuns 必须 >= 1", nameof(tierRuns));
        }

        _fanOuts = fanOuts;
        _actorCounts = actorCounts;
        this.tierRuns = tierRuns;
    }
    public IEnumerator<int> GetFanOuts() => _fanOuts.GetEnumerator();
    public IEnumerator<int> GetActorCounts() => _actorCounts.GetEnumerator();
}