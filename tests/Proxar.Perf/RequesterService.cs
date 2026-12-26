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
using Proxar.Tasks;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace Proxar.Perf;


public partial class RequesterService : ServiceBase
{
    private List<EchoServiceProxyClass> _targets = null!;
    private int testCount = 0;
    private byte[] _payload = Array.Empty<byte>();

    [AllowNull]
    private Func<ZFTask> TestFunc;

    private long _controllerId;

    public ResultRecord resultRecord = new ResultRecord();
    public List<ZFTask> Tasks = new List<ZFTask>();

    [ServiceMethod]
    [ServiceMethodAction(true)]
    private void Init(InitArg arg)
    {
        TestFunc = Call;
        _controllerId = arg.ControllerId;
        if (arg.PayloadBytes != null)
        {
            TestFunc = CallWithPayload;
        }
        _targets = arg.Targets;

        resultRecord.cost.EnsureCapacity(arg.MaxRecordSize);
        Tasks.EnsureCapacity(arg.MaxRecordSize);

    }


    [ServiceMethod]
    public async ZFTask BeginRound(RoundArg arg)
    {
        testCount = arg.TargetCount;
        resultRecord.Reset();
        Tasks.Clear();
        int fanOut = arg.FanOut;
        resultRecord.StartTimestamp = Stopwatch.GetTimestamp();
        for (int i = 0; i < fanOut; i++)
        {
            var task = TestFunc.Invoke();
            Tasks.Add(task);
        }

        foreach (var task in Tasks)
        {
            await task;
        }
        resultRecord.EndTimestamp = Stopwatch.GetTimestamp();

        Service.GetServiceProxy<HostServiceProxy>(_controllerId).Raw.RoundDone(this.GetServiceId(), resultRecord);
    }

    private async ZFTask Call()
    {
        var candidateCount = testCount;
        var idx = Random.Shared.Next(0, candidateCount);
        var targetServiceId = _targets[idx];

        long t0 = Stopwatch.GetTimestamp();
        try
        {
            await targetServiceId.Echo("Call");
        }
        catch
        {
            resultRecord._failures++;
        }
        var end = Stopwatch.GetTimestamp();
        resultRecord.cost.Add(end - t0);
    }

    private async ZFTask CallWithPayload()
    {
        var candidateCount = testCount;
        var idx = Random.Shared.Next(0, candidateCount);
        var targetServiceId = _targets[idx];

        long t0 = Stopwatch.GetTimestamp();
        try
        {
            await targetServiceId.ReceiveData(_payload);
        }
        catch
        {
            resultRecord._failures++;
        }
        var end = Stopwatch.GetTimestamp();
        resultRecord.cost.Add(end - t0);
    }
}

public class ResultRecord
{
    public List<long> cost = new List<long>();
    public int _failures;

    public long StartTimestamp;
    public long EndTimestamp;

    public void Reset()
    {
        cost?.Clear();
        _failures = 0;
    }
}

public struct InitArg
{
    public long ControllerId { get; set; }
    public byte[] PayloadBytes { get; set; }
    public int MaxRecordSize { get; set; }
    public List<EchoServiceProxyClass> Targets { get; set; }
}

public struct RoundArg
{
    public int FanOut { get; set; }
    public int TargetCount { get; set; }
}
