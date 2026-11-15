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


using FluentAssertions;
using Proxar.AppHost;

namespace FrameUnitTest.TestWorkerIdBitmap;
#pragma warning restore CS0649



#pragma warning disable CS0649

public class WorkerIdBitmapTest
{
    // ============================================================
    // 构造函数 / MaxWorkers
    // ============================================================

    [Fact]
    public void DefaultCtor_MaxWorkers_Is_16384()
    {
        var bitmap = new WorkerIdBitmap();
        bitmap.MaxWorkers.Should().Be(1 << 14);
        bitmap.MaxWorkers.Should().Be(16384);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(100)]
    [InlineData(1023)]
    [InlineData(16383)]
    [InlineData(16384)]
    [InlineData(16385)]
    [InlineData(1 << 20)]
    public void Ctor_Custom_MaxWorkers_Is_Stored(int maxWorkers)
    {
        var bitmap = new WorkerIdBitmap(maxWorkers);
        bitmap.MaxWorkers.Should().Be(maxWorkers);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    [InlineData(int.MinValue)]
    public void Ctor_NonPositive_MaxWorkers_Throws(int maxWorkers)
    {
        Action act = () => _ = new WorkerIdBitmap(maxWorkers);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    // ============================================================
    // Add / Contains
    // ============================================================

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(15)]
    [InlineData(16)]
    [InlineData(31)]
    [InlineData(32)]
    [InlineData(63)]
    [InlineData(64)]
    [InlineData(65)]
    [InlineData(127)]
    [InlineData(128)]
    [InlineData(1023)]
    [InlineData(1024)]
    [InlineData(2047)]
    [InlineData(4095)]
    [InlineData(8191)]
    [InlineData(16382)]
    [InlineData(16383)]
    public void Add_Then_Contains_True(int id)
    {
        var bitmap = new WorkerIdBitmap();
        bitmap.Add(id);
        bitmap.Contains(id).Should().BeTrue();
    }

    [Fact]
    public void Add_Is_Idempotent()
    {
        var bitmap = new WorkerIdBitmap();
        bitmap.Add(42);
        bitmap.Add(42);
        bitmap.Add(42);
        bitmap.Contains(42).Should().BeTrue();
        bitmap.Count().Should().Be(1);
    }

    [Fact]
    public void Add_All_Ids_In_Range_Then_All_True()
    {
        var bitmap = new WorkerIdBitmap(1024);
        for (int id = 0; id < 1024; id++)
            bitmap.Add(id);

        bitmap.Count().Should().Be(1024);
        for (int id = 0; id < 1024; id++)
            bitmap.Contains(id).Should().BeTrue();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(int.MinValue)]
    [InlineData(16384)]
    [InlineData(16385)]
    [InlineData(int.MaxValue)]
    public void Add_OutOfRange_Throws(int id)
    {
        var bitmap = new WorkerIdBitmap();
        Action act = () => bitmap.Add(id);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    // ============================================================
    // Remove
    // ============================================================

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(63)]
    [InlineData(64)]
    [InlineData(127)]
    [InlineData(128)]
    [InlineData(1023)]
    [InlineData(16383)]
    public void Remove_After_Add_Contains_False(int id)
    {
        var bitmap = new WorkerIdBitmap();
        bitmap.Add(id);
        bitmap.Contains(id).Should().BeTrue();

        bitmap.Remove(id);
        bitmap.Contains(id).Should().BeFalse();
    }

    [Fact]
    public void Remove_Not_Added_Is_NoOp()
    {
        var bitmap = new WorkerIdBitmap();
        bitmap.Remove(42);
        bitmap.Contains(42).Should().BeFalse();
        bitmap.Count().Should().Be(0);
    }

    [Fact]
    public void Remove_Is_Idempotent()
    {
        var bitmap = new WorkerIdBitmap();
        bitmap.Add(42);
        bitmap.Remove(42);
        bitmap.Remove(42);
        bitmap.Contains(42).Should().BeFalse();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    [InlineData(16384)]
    [InlineData(int.MaxValue)]
    public void Remove_OutOfRange_Throws(int id)
    {
        var bitmap = new WorkerIdBitmap();
        Action act = () => bitmap.Remove(id);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    // ============================================================
    // Contains
    // ============================================================

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(16383)]
    public void Contains_Not_Added_Is_False(int id)
    {
        var bitmap = new WorkerIdBitmap();
        bitmap.Contains(id).Should().BeFalse();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-2)]
    [InlineData(int.MinValue)]
    [InlineData(16384)]
    [InlineData(16385)]
    [InlineData(int.MaxValue)]
    public void Contains_OutOfRange_Throws(int id)
    {
        var bitmap = new WorkerIdBitmap();
        Action act = () => bitmap.Contains(id);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    // ============================================================
    // 自定义 MaxWorkers 的合法边界与越界
    // ============================================================

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(7, 6)]
    [InlineData(8, 7)]
    [InlineData(9, 8)]
    [InlineData(100, 0)]
    [InlineData(100, 99)]
    [InlineData(16384, 16383)]
    public void Custom_MaxWorkers_Legal_Boundary(int maxWorkers, int id)
    {
        var bitmap = new WorkerIdBitmap(maxWorkers);

        bitmap.Add(id);
        bitmap.Contains(id).Should().BeTrue();

        bitmap.Remove(id);
        bitmap.Contains(id).Should().BeFalse();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(7, 7)]
    [InlineData(8, 8)]
    [InlineData(9, 9)]
    [InlineData(100, 100)]
    [InlineData(100, 101)]
    [InlineData(16384, 16384)]
    public void Custom_MaxWorkers_OutOfRange_Throws(int maxWorkers, int id)
    {
        var bitmap = new WorkerIdBitmap(maxWorkers);

        bitmap.Invoking(b => b.Add(id)).Should().Throw<ArgumentOutOfRangeException>();
        bitmap.Invoking(b => b.Remove(id)).Should().Throw<ArgumentOutOfRangeException>();
        bitmap.Invoking(b => b.Contains(id)).Should().Throw<ArgumentOutOfRangeException>();
    }

    // ============================================================
    // 位隔离：同一 byte 内 8 个 bit 互不影响
    // ============================================================

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Single_Bit_Is_Isolated_Within_Byte(int bitPos)
    {
        var bitmap = new WorkerIdBitmap(8);
        bitmap.Add(bitPos);

        bitmap.Count().Should().Be(1);
        for (int i = 0; i < 8; i++)
            bitmap.Contains(i).Should().Be(i == bitPos);
    }

    // ============================================================
    // 组合 / 交错
    // ============================================================

    [Fact]
    public void Add_Remove_Interleaved_Works()
    {
        var bitmap = new WorkerIdBitmap();

        for (int i = 0; i < 100; i += 2) bitmap.Add(i);   // 偶数
        for (int i = 1; i < 100; i += 2) bitmap.Add(i);   // 奇数
        for (int i = 0; i < 50; i++) bitmap.Remove(i); // 移除前 50

        bitmap.Count().Should().Be(50);
        for (int i = 0; i < 50; i++) bitmap.Contains(i).Should().BeFalse();
        for (int i = 50; i < 100; i++) bitmap.Contains(i).Should().BeTrue();
    }

    [Fact]
    public void Clear_Resets_All()
    {
        var bitmap = new WorkerIdBitmap(1024);
        for (int i = 0; i < 1024; i++) bitmap.Add(i);
        bitmap.Count().Should().Be(1024);

        bitmap.Clear();

        bitmap.Count().Should().Be(0);
        for (int i = 0; i < 1024; i++)
            bitmap.Contains(i).Should().BeFalse();
    }

    // ============================================================
    // 随机操作 对拍 参考模型（抓位运算细节 bug）
    // ============================================================

    [Fact]
    public void Random_Ops_Match_Reference_Model()
    {
        var rng = new Random(12345);
        var bitmap = new WorkerIdBitmap(1024);
        var model = new bool[1024];

        for (int step = 0; step < 10000; step++)
        {
            int id = rng.Next(0, 1024);
            switch (rng.Next(3))
            {
                case 0:
                    bitmap.Add(id);
                    model[id] = true;
                    break;
                case 1:
                    bitmap.Remove(id);
                    model[id] = false;
                    break;
                default:
                    bitmap.Contains(id).Should().Be(model[id]);
                    break;
            }
        }

        for (int id = 0; id < 1024; id++)
            bitmap.Contains(id).Should().Be(model[id]);
        bitmap.Count().Should().Be(model.Count(x => x));
    }
}

#pragma warning restore CS0649