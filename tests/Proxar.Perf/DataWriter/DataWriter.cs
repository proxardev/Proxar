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


using System.Text;

namespace Proxar.Perf;

/// <summary>
/// CSV 写出骨架：列定义与行内容由派生类决定，
/// 基类负责建目录、写表头、换行、Flush 与释放。
/// 适用于「每 (tier, run) 一行」的摘要文件。
/// </summary>
/// <typeparam name="T">每行数据的类型，作为 OnWriteTier 的入参。</typeparam>
public abstract class DataWriter<T> : IDisposable
{
    /// <summary>
    /// 表头。基类构造函数中会读取此属性，因此必须用静态字段或表达式体实现；
    /// 不要用实例属性初始化器（此时派生类字段尚未初始化，会读到 null）。
    /// </summary>
    public abstract string[] Columns { get; }

    private readonly StreamWriter _w;
    private bool _disposed;

    protected DataWriter(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _w = new StreamWriter(path, append: false, new UTF8Encoding(false));
        _w.WriteLine(string.Join(",", Columns));
    }

    public void WriteTier(ref T data)
    {
        if (_disposed)
            throw new ObjectDisposedException(GetType().Name);

        OnWriteTier(_w, ref data);
        _w.WriteLine();
    }

    protected abstract void OnWriteTier(StreamWriter w, ref T data);

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _w.Dispose();
    }
}
