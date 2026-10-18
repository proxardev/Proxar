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


using Proxar.CachePool.Interfaces;
using Proxar.CustomAttribute;
using Proxar.Timer.Interfaces;
namespace Proxar.Timer.Extensions;

internal static partial class IProxarTimerTaskExtensions
{
    public static void CheckReturnOrDispose(this IProxarTimerTask self)
    {
        if (self is IPoolable2 poolable2)
        {
            poolable2.ReturnToPool();
        }
        else if (self is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }

    [FunctionCache]
    internal static void CancelTimerCallBack(long id, TimerTask timerTask, bool cancel)
    {
        if (cancel)
        {

            if (timerTask is IProxarTimerTask timerTask1)
            {
                timerTask1.CheckReturnOrDispose();
            }
        }
    }
}