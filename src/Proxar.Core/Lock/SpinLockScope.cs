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


using Proxar.ServiceCore.Interfaces;

namespace Proxar.Threading;

internal sealed class SpinLockScope
{
    private SpinLock _spinlock = new SpinLock();

    public void Execute(Action action)
    {
        bool lockTaken = false;
        try
        {
            _spinlock.Enter(ref lockTaken);
            action();
        }
        finally
        {
            if (lockTaken)
            {
                _spinlock.Exit(false);
            }
        }
    }

    public T Execute<T>(Func<T> action)
    {
        bool lockTaken = false;
        try
        {
            _spinlock.Enter(ref lockTaken);
            return action();
        }
        finally
        {
            if (lockTaken)
            {
                _spinlock.Exit(false);
            }
        }
    }

    public T Execute<T>(IAction<T> action)
    {
        bool lockTaken = false;
        try
        {
            _spinlock.Enter(ref lockTaken);
            return action.Execute();
        }
        finally
        {
            if (lockTaken)
            {
                _spinlock.Exit(false);
            }
        }
    }

    public void Execute<T>(Action<T> action, T args)
    {
        bool lockTaken = false;
        try
        {
            _spinlock.Enter(ref lockTaken);
            action(args);
        }
        finally
        {
            if (lockTaken)
            {
                _spinlock.Exit(false);
            }
        }
    }
    public bool Execute<T>(Func<T, bool> action, T args)
    {
        bool lockTaken = false;
        try
        {
            _spinlock.Enter(ref lockTaken);
            return action(args);
        }
        finally
        {
            if (lockTaken)
            {
                _spinlock.Exit(false);
            }
        }
    }

    public bool Execute<T, T2>(Func<T, T2, bool> action, T args, T2 args2)
    {
        bool lockTaken = false;
        try
        {
            _spinlock.Enter(ref lockTaken);
            return action(args, args2);
        }
        finally
        {
            if (lockTaken)
            {
                _spinlock.Exit(false);
            }
        }
    }
}