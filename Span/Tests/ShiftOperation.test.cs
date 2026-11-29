namespace Gubbins.Span.Tests;

public abstract class ShiftOperationTestsBase<T> where T : unmanaged
{
    protected abstract ISpanShift<T> CreateOperation();
    protected abstract T[] GetSource();
    protected abstract int GetShiftCount();
    protected abstract T GetSentinel();
    protected abstract T ShiftLeftScalar(T value, int count);
    protected abstract T ShiftRightScalar(T value, int count);

    [Test]
    public void ShiftLeft_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var src = GetSource();
        var count = GetShiftCount();
        var result = new T[src.Length];
        op.ShiftLeft(src, count, result);
        for (var i = 0; i < src.Length; i++)
            Assert.That(result[i], Is.EqualTo(ShiftLeftScalar(src[i], count)), $"ShiftLeft failed at {i}");
    }

    [Test]
    public void ShiftRight_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var src = GetSource();
        var count = GetShiftCount();
        var result = new T[src.Length];
        op.ShiftRight(src, count, result);
        for (var i = 0; i < src.Length; i++)
            Assert.That(result[i], Is.EqualTo(ShiftRightScalar(src[i], count)), $"ShiftRight failed at {i}");
    }

    [Test]
    public void ShiftLeftMasked_ShouldOnlyWriteSelectedLanes()
    {
        var op = CreateOperation();
        var src = GetSource();
        var count = GetShiftCount();
        var mask = CreateMask(src.Length);
        var result = CreateSentinelArray(src.Length);

        op.ShiftLeftMasked(src, count, result, mask);

        for (var i = 0; i < src.Length; i++)
        {
            var expected = mask[i] ? ShiftLeftScalar(src[i], count) : GetSentinel();
            Assert.That(result[i], Is.EqualTo(expected), $"ShiftLeftMasked failed at {i}");
        }
    }

    [Test]
    public void ShiftRightMasked_ShouldOnlyWriteSelectedLanes()
    {
        var op = CreateOperation();
        var src = GetSource();
        var count = GetShiftCount();
        var mask = CreateMask(src.Length);
        var result = CreateSentinelArray(src.Length);

        op.ShiftRightMasked(src, count, result, mask);

        for (var i = 0; i < src.Length; i++)
        {
            var expected = mask[i] ? ShiftRightScalar(src[i], count) : GetSentinel();
            Assert.That(result[i], Is.EqualTo(expected), $"ShiftRightMasked failed at {i}");
        }
    }

    [Test]
    public void MaskedShift_WithInPlaceResult_ShouldUpdateSelectedLanesOnly()
    {
        var op = CreateOperation();
        var values = GetSource();
        var count = GetShiftCount();
        var mask = CreateMask(values.Length);
        var expected = (T[])values.Clone();
        for (var i = 0; i < expected.Length; i++)
        {
            if (mask[i])
            {
                expected[i] = ShiftLeftScalar(expected[i], count);
            }
        }

        op.ShiftLeftMasked(values, count, values, mask);

        Assert.That(values, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void MaskedShift_WithShortMask_ShouldThrow()
    {
        var op = CreateOperation();
        var src = GetSource();
        var result = new T[src.Length];

        Assert.Throws<ArgumentException>(() => op.ShiftLeftMasked(src, GetShiftCount(), result, new bool[src.Length - 1]));
    }

    [Test]
    public void MaskedShift_LargeSpan_ShouldMatchScalar()
    {
        const int count = 70_000;
        var op = CreateOperation();
        var pattern = GetSource();
        var src = new T[count];
        for (var i = 0; i < count; i++)
        {
            src[i] = pattern[i % pattern.Length];
        }

        var mask = CreateMask(count);
        var result = CreateSentinelArray(count);
        op.ShiftRightMasked(src, GetShiftCount(), result, mask);

        // Sampling covers the vector blocks, the scalar tail and the parallel worker boundaries.
        for (var i = 0; i < count; i += 997)
        {
            var expected = mask[i] ? ShiftRightScalar(src[i], GetShiftCount()) : GetSentinel();
            Assert.That(result[i], Is.EqualTo(expected), $"MaskedShift large span failed at {i}");
        }
    }

    [Test]
    public void Registry_ShouldResolveMaskedShift()
    {
        Assert.That(SpanOperations.GetOperation<T, ISpanShift<T>>(), Is.Not.Null);
    }

    private static bool[] CreateMask(int length)
    {
        var mask = new bool[length];
        for (var i = 0; i < length; i++)
        {
            mask[i] = i % 2 == 0;
        }

        return mask;
    }

    private T[] CreateSentinelArray(int length)
    {
        var values = new T[length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = GetSentinel();
        }

        return values;
    }
}

[TestFixture]
public class SerialIntShiftOperationTests : ShiftOperationTestsBase<int>
{
    protected override ISpanShift<int> CreateOperation() => new SerialIntOperation();
    protected override int[] GetSource() => [1, -2, 7, 15, 0, 123456, -9999];
    protected override int GetShiftCount() => 2;
    protected override int GetSentinel() => 99;
    protected override int ShiftLeftScalar(int value, int count) => value << count;
    protected override int ShiftRightScalar(int value, int count) => value >> count;
}

[TestFixture]
public class SerialUintShiftOperationTests : ShiftOperationTestsBase<uint>
{
    protected override ISpanShift<uint> CreateOperation() => new SerialUintOperation();
    protected override uint[] GetSource() => [1, 2, 7, 15, 0, 123456, 9999];
    protected override int GetShiftCount() => 2;
    protected override uint GetSentinel() => 99;
    protected override uint ShiftLeftScalar(uint value, int count) => value << count;
    protected override uint ShiftRightScalar(uint value, int count) => value >> count;
}

[TestFixture]
public class SerialLongShiftOperationTests : ShiftOperationTestsBase<long>
{
    protected override ISpanShift<long> CreateOperation() => new SerialLongOperation();
    protected override long[] GetSource() => [1L, -2L, 7L, 15L, 0L, 1234567890123L, -999999999L];
    protected override int GetShiftCount() => 3;
    protected override long GetSentinel() => 99;
    protected override long ShiftLeftScalar(long value, int count) => value << count;
    protected override long ShiftRightScalar(long value, int count) => value >> count;
}

[TestFixture]
public class SerialUlongShiftOperationTests : ShiftOperationTestsBase<ulong>
{
    protected override ISpanShift<ulong> CreateOperation() => new SerialUlongOperation();
    protected override ulong[] GetSource() => [1UL, 2UL, 7UL, 15UL, 0UL, 1234567890123UL, 999999999UL];
    protected override int GetShiftCount() => 3;
    protected override ulong GetSentinel() => 99;
    protected override ulong ShiftLeftScalar(ulong value, int count) => value << count;
    protected override ulong ShiftRightScalar(ulong value, int count) => value >> count;
}

[TestFixture]
public class ParallelIntShiftOperationTests : ShiftOperationTestsBase<int>
{
    protected override ISpanShift<int> CreateOperation() => new ParallelIntOperation();
    protected override int[] GetSource() => [1, -2, 7, 15, 0, 123456, -9999];
    protected override int GetShiftCount() => 2;
    protected override int GetSentinel() => 99;
    protected override int ShiftLeftScalar(int value, int count) => value << count;
    protected override int ShiftRightScalar(int value, int count) => value >> count;
}

[TestFixture]
public class ParallelUintShiftOperationTests : ShiftOperationTestsBase<uint>
{
    protected override ISpanShift<uint> CreateOperation() => new ParallelUintOperation();
    protected override uint[] GetSource() => [1, 2, 7, 15, 0, 123456, 9999];
    protected override int GetShiftCount() => 2;
    protected override uint GetSentinel() => 99;
    protected override uint ShiftLeftScalar(uint value, int count) => value << count;
    protected override uint ShiftRightScalar(uint value, int count) => value >> count;
}

[TestFixture]
public class ParallelLongShiftOperationTests : ShiftOperationTestsBase<long>
{
    protected override ISpanShift<long> CreateOperation() => new ParallelLongOperation();
    protected override long[] GetSource() => [1L, -2L, 7L, 15L, 0L, 1234567890123L, -999999999L];
    protected override int GetShiftCount() => 3;
    protected override long GetSentinel() => 99;
    protected override long ShiftLeftScalar(long value, int count) => value << count;
    protected override long ShiftRightScalar(long value, int count) => value >> count;
}

[TestFixture]
public class ParallelUlongShiftOperationTests : ShiftOperationTestsBase<ulong>
{
    protected override ISpanShift<ulong> CreateOperation() => new ParallelUlongOperation();
    protected override ulong[] GetSource() => [1UL, 2UL, 7UL, 15UL, 0UL, 1234567890123UL, 999999999UL];
    protected override int GetShiftCount() => 3;
    protected override ulong GetSentinel() => 99;
    protected override ulong ShiftLeftScalar(ulong value, int count) => value << count;
    protected override ulong ShiftRightScalar(ulong value, int count) => value >> count;
}
#if NET7_0_OR_GREATER
[TestFixture]
public class SimdIntShiftOperationTests : ShiftOperationTestsBase<int>
{
    protected override ISpanShift<int> CreateOperation() => new SimdIntOperation();
    protected override int[] GetSource() => [1, -2, 7, 15, 0, 123456, -9999];
    protected override int GetShiftCount() => 2;
    protected override int GetSentinel() => 99;
    protected override int ShiftLeftScalar(int value, int count) => value << count;
    protected override int ShiftRightScalar(int value, int count) => value >> count;
}

[TestFixture]
public class SimdUintShiftOperationTests : ShiftOperationTestsBase<uint>
{
    protected override ISpanShift<uint> CreateOperation() => new SimdUintOperation();
    protected override uint[] GetSource() => [1, 2, 7, 15, 0, 123456, 9999];
    protected override int GetShiftCount() => 2;
    protected override uint GetSentinel() => 99;
    protected override uint ShiftLeftScalar(uint value, int count) => value << count;
    protected override uint ShiftRightScalar(uint value, int count) => value >> count;
}

[TestFixture]
public class SimdLongShiftOperationTests : ShiftOperationTestsBase<long>
{
    protected override ISpanShift<long> CreateOperation() => new SimdLongOperation();
    protected override long[] GetSource() => [1L, -2L, 7L, 15L, 0L, 1234567890123L, -999999999L];
    protected override int GetShiftCount() => 3;
    protected override long GetSentinel() => 99;
    protected override long ShiftLeftScalar(long value, int count) => value << count;
    protected override long ShiftRightScalar(long value, int count) => value >> count;
}

[TestFixture]
public class SimdUlongShiftOperationTests : ShiftOperationTestsBase<ulong>
{
    protected override ISpanShift<ulong> CreateOperation() => new SimdUlongOperation();
    protected override ulong[] GetSource() => [1UL, 2UL, 7UL, 15UL, 0UL, 1234567890123UL, 999999999UL];
    protected override int GetShiftCount() => 3;
    protected override ulong GetSentinel() => 99;
    protected override ulong ShiftLeftScalar(ulong value, int count) => value << count;
    protected override ulong ShiftRightScalar(ulong value, int count) => value >> count;
}

[TestFixture]
public class ParallelSimdIntShiftOperationTests : ShiftOperationTestsBase<int>
{
    protected override ISpanShift<int> CreateOperation() => new ParallelSimdIntOperation();
    protected override int[] GetSource() => [1, -2, 7, 15, 0, 123456, -9999];
    protected override int GetShiftCount() => 2;
    protected override int GetSentinel() => 99;
    protected override int ShiftLeftScalar(int value, int count) => value << count;
    protected override int ShiftRightScalar(int value, int count) => value >> count;
}

[TestFixture]
public class ParallelSimdUintShiftOperationTests : ShiftOperationTestsBase<uint>
{
    protected override ISpanShift<uint> CreateOperation() => new ParallelSimdUintOperation();
    protected override uint[] GetSource() => [1, 2, 7, 15, 0, 123456, 9999];
    protected override int GetShiftCount() => 2;
    protected override uint GetSentinel() => 99;
    protected override uint ShiftLeftScalar(uint value, int count) => value << count;
    protected override uint ShiftRightScalar(uint value, int count) => value >> count;
}

[TestFixture]
public class ParallelSimdLongShiftOperationTests : ShiftOperationTestsBase<long>
{
    protected override ISpanShift<long> CreateOperation() => new ParallelSimdLongOperation();
    protected override long[] GetSource() => [1L, -2L, 7L, 15L, 0L, 1234567890123L, -999999999L];
    protected override int GetShiftCount() => 3;
    protected override long GetSentinel() => 99;
    protected override long ShiftLeftScalar(long value, int count) => value << count;
    protected override long ShiftRightScalar(long value, int count) => value >> count;
}

[TestFixture]
public class ParallelSimdUlongShiftOperationTests : ShiftOperationTestsBase<ulong>
{
    protected override ISpanShift<ulong> CreateOperation() => new ParallelSimdUlongOperation();
    protected override ulong[] GetSource() => [1UL, 2UL, 7UL, 15UL, 0UL, 1234567890123UL, 999999999UL];
    protected override int GetShiftCount() => 3;
    protected override ulong GetSentinel() => 99;
    protected override ulong ShiftLeftScalar(ulong value, int count) => value << count;
    protected override ulong ShiftRightScalar(ulong value, int count) => value >> count;
}
#endif
