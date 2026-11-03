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


namespace Proxar.ServiceCore.Dispatch;

internal class MonitorThread
{
    internal Thread Thread { get; set; }
    internal CancellationTokenSource Cts = new();

    internal void MonitorLoop()
    {

        while (!Cts.Token.IsCancellationRequested)
        {
            Thread.Sleep(1000 * 3);

            CheckAwakeWorkerThread();
        }
    }

    public MonitorThread()
    {

        Thread = new Thread(MonitorLoop)
        {
            IsBackground = true,
            Name = "Frame Worker"
        };
        Thread.Start();
    }


    private void CheckAwakeWorkerThread()
    {
        var fullWorkdCnt = 0;
        foreach (var record in WorkerSignal.ThreadStateRecords)
        {
            fullWorkdCnt += Volatile.Read(ref record.FullWork);
        }
        var awakeCnt = Math.Max(1, fullWorkdCnt / 2);
        if (awakeCnt <= 0)
        {
            return;
        }
        WorkerSignal.WakeSome(awakeCnt);
    }
}
