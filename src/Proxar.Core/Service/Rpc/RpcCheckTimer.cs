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


using Proxar.ActorSingletonCore;
using Proxar.Time;
using Proxar.Timer;

namespace Proxar.ServiceCore.Rpc;

internal class RpcCheckTimer : ActorSingleton<RpcCheckTimer>
{
    private TimerBase timer = new TimerBase();

    private Queue<RpcTimeoutCheckData> _queue = new Queue<RpcTimeoutCheckData>();
    private long CheckTimerId = 0;

    private Action check = null!;
    private Action Check
    {
        get
        {
            if (check == null)
            {
                check = CheckHandleTimeoutRpc;
            }
            return check;
        }
    }

    public void Enqueue(long rpcId, long endTime)
    {
        if (this.CheckTimerId == 0)
        {
            this.SetCheckTimer();
        }
        var data = new RpcTimeoutCheckData()
        {
            RpcId = rpcId,
            EndTime = endTime
        };
        _queue.Enqueue(data);
    }

    private void SetCheckTimer()
    {
        this.CheckTimerId = this.timer.TimerCall(1000 * 10, Check);
    }

    private void CheckHandleTimeoutRpc()
    {
        this.CheckTimerId = 0;
        var cnt = _queue.Count;
        if (cnt == 0)
        {
            return;
        }
        this.SetCheckTimer();
        var now = FrameTimeHelper.GetSeconds();
        var service = ActorThreadScope.Service;

        for (int i = 0; i < cnt; i++)
        {
            var data = _queue.Peek();
            var rpcId = data.RpcId;
            if (data.EndTime > now)
            {
                if (!service.IsPending(rpcId))
                {
                    _queue.Dequeue();
                    continue;
                }
                break;
            }

            _queue.Dequeue();
            var elapsedSeconds = now - data.EndTime;
            var penddingTable = service.PopPendingTableByMsgSeq(rpcId);
            penddingTable?.SetTimeout(rpcId, elapsedSeconds);

        }
    }

    public override void Dispose()
    {
    }
}