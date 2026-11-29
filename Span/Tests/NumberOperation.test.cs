namespace Gubbins.Span.Tests;

public abstract class NumberOperationTestsBase<T> where T : unmanaged
{
    protected abstract ISpanNumberOperation<T> CreateOperation();
    protected abstract T[] CreateReduceSource();
    protected abstract (T[] left, T[] right) CreatePairSources();
    protected abstract (T[] src, T operand) CreateOperandSource();

    [Test]
    public void GetMax_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var src = CreateReduceSource();
        var expected = GetMaxScalar(src);

        var actual = op.GetMax(src);

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void GetMin_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var src = CreateReduceSource();
        var expected = GetMinScalar(src);

        var actual = op.GetMin(src);

        Assert.That(actual, Is.EqualTo(expected));
    }

    [Test]
    public void Max_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var (left, right) = CreatePairSources();
        var result = new T[left.Length];

        op.Max(left, right, result);

        var expected = new T[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = GreaterThan(left[i], right[i]) ? left[i] : right[i];
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void Min_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var (left, right) = CreatePairSources();
        var result = new T[left.Length];

        op.Min(left, right, result);

        var expected = new T[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = LessThan(left[i], right[i]) ? left[i] : right[i];
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void Add_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var (src, operand) = CreateOperandSource();
        var result = new T[src.Length];

        op.Add(src, operand, result);

        var expected = new T[src.Length];
        for (var i = 0; i < src.Length; i++)
        {
            expected[i] = AddScalar(src[i], operand);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void Subtract_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var (src, operand) = CreateOperandSource();
        var result = new T[src.Length];

        op.Subtract(src, operand, result);

        var expected = new T[src.Length];
        for (var i = 0; i < src.Length; i++)
        {
            expected[i] = SubtractScalar(src[i], operand);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void Multiply_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var (src, operand) = CreateOperandSource();
        var result = new T[src.Length];

        op.Multiply(src, operand, result);

        var expected = new T[src.Length];
        for (var i = 0; i < src.Length; i++)
        {
            expected[i] = MultiplyScalar(src[i], operand);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void Divide_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var (src, operand) = CreateOperandSource();
        var result = new T[src.Length];

        op.Divide(src, operand, result);

        var expected = new T[src.Length];
        for (var i = 0; i < src.Length; i++)
        {
            expected[i] = DivideScalar(src[i], operand);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void Modulo_ShouldMatchScalar()
    {
        var op = CreateOperation();
        var (src, operand) = CreateOperandSource();
        var result = new T[src.Length];

        op.Modulo(src, operand, result);

        var expected = new T[src.Length];
        for (var i = 0; i < src.Length; i++)
        {
            expected[i] = ModuloScalar(src[i], operand);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    private static T GetMaxScalar(T[] src)
    {
        var max = src[0];
        for (var i = 1; i < src.Length; i++)
        {
            if (GreaterThan(src[i], max))
            {
                max = src[i];
            }
        }

        return max;
    }

    private static T GetMinScalar(T[] src)
    {
        var min = src[0];
        for (var i = 1; i < src.Length; i++)
        {
            if (LessThan(src[i], min))
            {
                min = src[i];
            }
        }

        return min;
    }

    private static bool GreaterThan(T left, T right) => Comparer<T>.Default.Compare(left, right) > 0;
    private static bool LessThan(T left, T right) => Comparer<T>.Default.Compare(left, right) < 0;

    protected abstract T AddScalar(T left, T right);
    protected abstract T SubtractScalar(T left, T right);
    protected abstract T MultiplyScalar(T left, T right);
    protected abstract T DivideScalar(T left, T right);
    protected abstract T ModuloScalar(T left, T right);
}

public abstract class IntNumberOperationTestsBase : NumberOperationTestsBase<int>
{
    protected override int[] CreateReduceSource() => [3, -2, 7, 7, 0, -9, 5];

    protected override (int[] left, int[] right) CreatePairSources() =>
        ([1, -5, 9, 4, 0], [2, -5, 3, 10, 0]);

    protected override (int[] src, int operand) CreateOperandSource() =>
        ([3, -2, 7, 0, -9, 5], 2);

    protected override int AddScalar(int left, int right) => left + right;
    protected override int SubtractScalar(int left, int right) => left - right;
    protected override int MultiplyScalar(int left, int right) => left * right;
    protected override int DivideScalar(int left, int right) => left / right;
    protected override int ModuloScalar(int left, int right) => left % right;
}

public abstract class LongNumberOperationTestsBase : NumberOperationTestsBase<long>
{
    protected override long[] CreateReduceSource() => [3L, -2L, 7L, 7L, 0L, -9L, 5L];

    protected override (long[] left, long[] right) CreatePairSources() =>
        ([1L, -5L, 9L, 4L, 0L], [2L, -5L, 3L, 10L, 0L]);

    protected override (long[] src, long operand) CreateOperandSource() =>
        ([3L, -2L, 7L, 0L, -9L, 5L], 2L);

    protected override long AddScalar(long left, long right) => left + right;
    protected override long SubtractScalar(long left, long right) => left - right;
    protected override long MultiplyScalar(long left, long right) => left * right;
    protected override long DivideScalar(long left, long right) => left / right;
    protected override long ModuloScalar(long left, long right) => left % right;
}

public abstract class UintNumberOperationTestsBase : NumberOperationTestsBase<uint>
{
    protected override uint[] CreateReduceSource() => [3u, 2u, 7u, 7u, 0u, 9u, 5u];

    protected override (uint[] left, uint[] right) CreatePairSources() =>
        ([1u, 5u, 9u, 4u, 0u], [2u, 5u, 3u, 10u, 0u]);

    protected override (uint[] src, uint operand) CreateOperandSource() =>
        ([3u, 2u, 7u, 0u, 9u, 5u], 2u);

    protected override uint AddScalar(uint left, uint right) => left + right;
    protected override uint SubtractScalar(uint left, uint right) => left - right;
    protected override uint MultiplyScalar(uint left, uint right) => left * right;
    protected override uint DivideScalar(uint left, uint right) => left / right;
    protected override uint ModuloScalar(uint left, uint right) => left % right;
}

public abstract class UlongNumberOperationTestsBase : NumberOperationTestsBase<ulong>
{
    protected override ulong[] CreateReduceSource() => [3ul, 2ul, 7ul, 7ul, 0ul, 9ul, 5ul];

    protected override (ulong[] left, ulong[] right) CreatePairSources() =>
        ([1ul, 5ul, 9ul, 4ul, 0ul], [2ul, 5ul, 3ul, 10ul, 0ul]);

    protected override (ulong[] src, ulong operand) CreateOperandSource() =>
        ([3ul, 2ul, 7ul, 0ul, 9ul, 5ul], 2ul);

    protected override ulong AddScalar(ulong left, ulong right) => left + right;
    protected override ulong SubtractScalar(ulong left, ulong right) => left - right;
    protected override ulong MultiplyScalar(ulong left, ulong right) => left * right;
    protected override ulong DivideScalar(ulong left, ulong right) => left / right;
    protected override ulong ModuloScalar(ulong left, ulong right) => left % right;
}

public abstract class FloatNumberOperationTestsBase : NumberOperationTestsBase<float>
{
    protected override float[] CreateReduceSource() => [3.5f, -2f, 7f, 7.25f, 0f, -9f, 5.1f];

    protected override (float[] left, float[] right) CreatePairSources() =>
        ([1.5f, -5.1f, 9f, 4.2f, 0f], [2.5f, -5.1f, 3f, 10.1f, 0f]);

    protected override (float[] src, float operand) CreateOperandSource() =>
        ([3.5f, -2f, 7f, 0f, -9f, 5.1f], 2f);

    protected override float AddScalar(float left, float right) => left + right;
    protected override float SubtractScalar(float left, float right) => left - right;
    protected override float MultiplyScalar(float left, float right) => left * right;
    protected override float DivideScalar(float left, float right) => left / right;
    protected override float ModuloScalar(float left, float right) => left % right;
}

public abstract class DoubleNumberOperationTestsBase : NumberOperationTestsBase<double>
{
    protected override double[] CreateReduceSource() => [3.5, -2.0, 7.0, 7.25, 0.0, -9.0, 5.1];

    protected override (double[] left, double[] right) CreatePairSources() =>
        ([1.5, -5.1, 9.0, 4.2, 0.0], [2.5, -5.1, 3.0, 10.1, 0.0]);

    protected override (double[] src, double operand) CreateOperandSource() =>
        ([3.5, -2.0, 7.0, 0.0, -9.0, 5.1], 2.0);

    protected override double AddScalar(double left, double right) => left + right;
    protected override double SubtractScalar(double left, double right) => left - right;
    protected override double MultiplyScalar(double left, double right) => left * right;
    protected override double DivideScalar(double left, double right) => left / right;
    protected override double ModuloScalar(double left, double right) => left % right;
}

[TestFixture]
public class SerialIntNumberOperationTests : IntNumberOperationTestsBase
{
    protected override ISpanNumberOperation<int> CreateOperation() => new SerialNumberOperation<int>();
}

[TestFixture]
public class SerialLongNumberOperationTests : LongNumberOperationTestsBase
{
    protected override ISpanNumberOperation<long> CreateOperation() => new SerialNumberOperation<long>();
}

[TestFixture]
public class SerialUintNumberOperationTests : UintNumberOperationTestsBase
{
    protected override ISpanNumberOperation<uint> CreateOperation() => new SerialNumberOperation<uint>();
}

[TestFixture]
public class SerialUlongNumberOperationTests : UlongNumberOperationTestsBase
{
    protected override ISpanNumberOperation<ulong> CreateOperation() => new SerialNumberOperation<ulong>();
}

[TestFixture]
public class SerialFloatNumberOperationTests : FloatNumberOperationTestsBase
{
    protected override ISpanNumberOperation<float> CreateOperation() => new SerialNumberOperation<float>();
}

[TestFixture]
public class SerialDoubleNumberOperationTests : DoubleNumberOperationTestsBase
{
    protected override ISpanNumberOperation<double> CreateOperation() => new SerialNumberOperation<double>();
}

[TestFixture]
public class ParallelIntNumberOperationTests : IntNumberOperationTestsBase
{
    protected override ISpanNumberOperation<int> CreateOperation() => new ParallelNumberOperation<int>();
}

[TestFixture]
public class ParallelLongNumberOperationTests : LongNumberOperationTestsBase
{
    protected override ISpanNumberOperation<long> CreateOperation() => new ParallelNumberOperation<long>();
}

[TestFixture]
public class ParallelUintNumberOperationTests : UintNumberOperationTestsBase
{
    protected override ISpanNumberOperation<uint> CreateOperation() => new ParallelNumberOperation<uint>();
}

[TestFixture]
public class ParallelUlongNumberOperationTests : UlongNumberOperationTestsBase
{
    protected override ISpanNumberOperation<ulong> CreateOperation() => new ParallelNumberOperation<ulong>();
}

[TestFixture]
public class ParallelFloatNumberOperationTests : FloatNumberOperationTestsBase
{
    protected override ISpanNumberOperation<float> CreateOperation() => new ParallelNumberOperation<float>();
}

[TestFixture]
public class ParallelDoubleNumberOperationTests : DoubleNumberOperationTestsBase
{
    protected override ISpanNumberOperation<double> CreateOperation() => new ParallelNumberOperation<double>();
}

[TestFixture]
public class SimdIntNumberOperationTests : IntNumberOperationTestsBase
{
    protected override ISpanNumberOperation<int> CreateOperation() => new SimdNumberOperation<int>();
}

[TestFixture]
public class SimdLongNumberOperationTests : LongNumberOperationTestsBase
{
    protected override ISpanNumberOperation<long> CreateOperation() => new SimdNumberOperation<long>();
}

[TestFixture]
public class SimdUintNumberOperationTests : UintNumberOperationTestsBase
{
    protected override ISpanNumberOperation<uint> CreateOperation() => new SimdNumberOperation<uint>();
}

[TestFixture]
public class SimdUlongNumberOperationTests : UlongNumberOperationTestsBase
{
    protected override ISpanNumberOperation<ulong> CreateOperation() => new SimdNumberOperation<ulong>();
}

[TestFixture]
public class SimdFloatNumberOperationTests : FloatNumberOperationTestsBase
{
    protected override ISpanNumberOperation<float> CreateOperation() => new SimdNumberOperation<float>();
}

[TestFixture]
public class SimdDoubleNumberOperationTests : DoubleNumberOperationTestsBase
{
    protected override ISpanNumberOperation<double> CreateOperation() => new SimdNumberOperation<double>();
}

[TestFixture]
public class ParallelSimdIntNumberOperationTests : IntNumberOperationTestsBase
{
    protected override ISpanNumberOperation<int> CreateOperation() => new ParallelSimdNumberOperation<int>();
}

[TestFixture]
public class ParallelSimdLongNumberOperationTests : LongNumberOperationTestsBase
{
    protected override ISpanNumberOperation<long> CreateOperation() => new ParallelSimdNumberOperation<long>();
}

[TestFixture]
public class ParallelSimdUintNumberOperationTests : UintNumberOperationTestsBase
{
    protected override ISpanNumberOperation<uint> CreateOperation() => new ParallelSimdNumberOperation<uint>();
}

[TestFixture]
public class ParallelSimdUlongNumberOperationTests : UlongNumberOperationTestsBase
{
    protected override ISpanNumberOperation<ulong> CreateOperation() => new ParallelSimdNumberOperation<ulong>();
}

[TestFixture]
public class ParallelSimdFloatNumberOperationTests : FloatNumberOperationTestsBase
{
    protected override ISpanNumberOperation<float> CreateOperation() => new ParallelSimdNumberOperation<float>();
}

[TestFixture]
public class ParallelSimdDoubleNumberOperationTests : DoubleNumberOperationTestsBase
{
    protected override ISpanNumberOperation<double> CreateOperation() => new ParallelSimdNumberOperation<double>();
}

/// <summary>
/// Exercises the comparison surface that now lives on the number operation interfaces: whole-span equality,
/// sequence ordering, the element-wise masks and the masked arithmetic that consumes those masks.
/// </summary>
public abstract class ComparisonOperationTestsBase<T> where T : unmanaged
{
    protected abstract ISpanEquals<T> CreateEquals();

    protected abstract ISpanCompare<T> CreateCompare();

    protected abstract ISpanNumberOperation<T> CreateNumber();

    /// <summary>The registry mask this fixture's implementation was registered under.</summary>
    protected abstract IterationMode Mode { get; }

    protected abstract T[] CreateLeft();

    protected abstract T[] CreateRight();

    protected abstract T Operand { get; }

    protected abstract T Sentinel { get; }

    protected abstract T Add(T left, T right);

    protected abstract T Subtract(T left, T right);

    protected abstract T Multiply(T left, T right);

    protected abstract T Divide(T left, T right);

    protected abstract T Modulo(T left, T right);

    private static bool[] CreateMask(int length)
    {
        var mask = new bool[length];
        for (var i = 0; i < length; i++)
        {
            mask[i] = i % 3 != 0;
        }

        return mask;
    }

    private static T[] WithoutLast(T[] values)
    {
        var shorter = new T[values.Length - 1];
        Array.Copy(values, shorter, shorter.Length);
        return shorter;
    }

    private static bool Equals(T left, T right) => EqualityComparer<T>.Default.Equals(left, right);

    private static int Compare(T left, T right) => Comparer<T>.Default.Compare(left, right);

    private static bool IsGreaterThan(T left, T right) => Compare(left, right) > 0;

    private static bool IsGreaterThanOrEquals(T left, T right) => Compare(left, right) >= 0;

    private static bool IsLessThan(T left, T right) => Compare(left, right) < 0;

    private static bool IsLessThanOrEquals(T left, T right) => Compare(left, right) <= 0;

    private delegate void MaskedOperandApply(
        ISpanNumberOperation<T> operation,
        T[] src,
        T[] result,
        T operand,
        bool[] mask);

    private delegate void MaskedPairApply(
        ISpanNumberOperation<T> operation,
        T[] left,
        T[] right,
        T[] result,
        bool[] mask);

    [Test]
    public void EqualsAll_ShouldMatchScalar()
    {
        var op = CreateEquals();
        var left = CreateLeft();
        var right = CreateRight();

        Assert.That(op.EqualsAll(left, right), Is.False);
        Assert.That(op.EqualsAll(left, left), Is.True);
        Assert.That(op.EqualsAll(left, WithoutLast(right)), Is.False);
    }

    [Test]
    public void EqualsAll_EmptySpans_ShouldBeEqual()
    {
        var op = CreateEquals();

        Assert.That(op.EqualsAll(Array.Empty<T>(), Array.Empty<T>()), Is.True);
        Assert.That(op.EqualsAll(Array.Empty<T>(), CreateLeft()), Is.False);
    }

    [Test]
    public void EqualsAny_ShouldMatchScalar()
    {
        var op = CreateEquals();
        var left = CreateLeft();
        var right = CreateRight();

        var expected = false;
        for (var i = 0; i < Math.Min(left.Length, right.Length); i++)
        {
            if (!Equals(left[i], right[i]))
            {
                continue;
            }

            expected = true;
            break;
        }

        Assert.That(op.EqualsAny(left, right), Is.EqualTo(expected));
        Assert.That(op.EqualsAny(left, CreateSentinelArray(left.Length)), Is.False);
        Assert.That(op.EqualsAny(left, left), Is.True);
    }

    [Test]
    public void Compare_Sequence_ShouldMatchScalarLexicographicOrder()
    {
        var op = CreateCompare();
        var left = CreateLeft();
        var right = CreateRight();

        Assert.That(op.Compare(left, right), Is.EqualTo(ExpectedCompare(left, right)));
        Assert.That(op.Compare(right, left), Is.EqualTo(ExpectedCompare(right, left)));
        Assert.That(op.Compare(left, left), Is.Zero);
        Assert.That(op.Compare(left, WithoutLast(left)), Is.Positive);
        Assert.That(op.Compare(WithoutLast(left), left), Is.Negative);
    }

    [Test]
    public void Compare_ElementWise_ShouldMatchScalar()
    {
        var op = CreateCompare();
        var left = CreateLeft();
        var right = CreateRight();
        var result = new int[left.Length];

        op.Compare(left, right, result);

        var expected = new int[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = Math.Sign(Compare(left[i], right[i]));
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void EqualsMask_ShouldMatchScalar()
    {
        var op = CreateEquals();
        var left = CreateLeft();
        var right = CreateRight();
        var result = new bool[left.Length];

        op.Equals(left, right, result);

        var expected = new bool[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = Equals(left[i], right[i]);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void NotEqualsMask_ShouldMatchScalar()
    {
        var op = CreateEquals();
        var left = CreateLeft();
        var right = CreateRight();
        var result = new bool[left.Length];

        op.NotEquals(left, right, result);

        var expected = new bool[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = !Equals(left[i], right[i]);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void GreaterThanMask_ShouldMatchScalar()
    {
        var op = CreateCompare();
        var left = CreateLeft();
        var right = CreateRight();
        var result = new bool[left.Length];

        op.GreaterThan(left, right, result);

        var expected = new bool[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = IsGreaterThan(left[i], right[i]);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void GreaterThanOrEqualsMask_ShouldMatchScalar()
    {
        var op = CreateCompare();
        var left = CreateLeft();
        var right = CreateRight();
        var result = new bool[left.Length];

        op.GreaterThanOrEquals(left, right, result);

        var expected = new bool[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = IsGreaterThanOrEquals(left[i], right[i]);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void LessThanMask_ShouldMatchScalar()
    {
        var op = CreateCompare();
        var left = CreateLeft();
        var right = CreateRight();
        var result = new bool[left.Length];

        op.LessThan(left, right, result);

        var expected = new bool[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = IsLessThan(left[i], right[i]);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void LessThanOrEqualsMask_ShouldMatchScalar()
    {
        var op = CreateCompare();
        var left = CreateLeft();
        var right = CreateRight();
        var result = new bool[left.Length];

        op.LessThanOrEquals(left, right, result);

        var expected = new bool[left.Length];
        for (var i = 0; i < left.Length; i++)
        {
            expected[i] = IsLessThanOrEquals(left[i], right[i]);
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void AddMasked_ShouldOnlyWriteSelectedLanes()
    {
        AssertMaskedOperand(
            static (op, src, result, operand, mask) => op.AddMasked(src, operand, result, mask),
            Add);
    }

    [Test]
    public void SubtractMasked_ShouldOnlyWriteSelectedLanes()
    {
        AssertMaskedOperand(
            static (op, src, result, operand, mask) => op.SubtractMasked(src, operand, result, mask),
            Subtract);
    }

    [Test]
    public void MultiplyMasked_ShouldOnlyWriteSelectedLanes()
    {
        AssertMaskedOperand(
            static (op, src, result, operand, mask) => op.MultiplyMasked(src, operand, result, mask),
            Multiply);
    }

    [Test]
    public void DivideMasked_ShouldOnlyWriteSelectedLanes()
    {
        AssertMaskedOperand(
            static (op, src, result, operand, mask) => op.DivideMasked(src, operand, result, mask),
            Divide);
    }

    [Test]
    public void ModuloMasked_ShouldOnlyWriteSelectedLanes()
    {
        AssertMaskedOperand(
            static (op, src, result, operand, mask) => op.ModuloMasked(src, operand, result, mask),
            Modulo);
    }

    [Test]
    public void MaxMasked_ShouldOnlyWriteSelectedLanes()
    {
        AssertMaskedPair(
            static (op, left, right, result, mask) => op.MaxMasked(left, right, result, mask),
            static (left, right) => IsGreaterThan(left, right) ? left : right);
    }

    [Test]
    public void MinMasked_ShouldOnlyWriteSelectedLanes()
    {
        AssertMaskedPair(
            static (op, left, right, result, mask) => op.MinMasked(left, right, result, mask),
            static (left, right) => IsLessThan(left, right) ? left : right);
    }

    [Test]
    public void MaskedOperand_WithInPlaceResult_ShouldUpdateSelectedLanesOnly()
    {
        var op = CreateNumber();
        var values = CreateLeft();
        var mask = CreateMask(values.Length);
        var expected = (T[])values.Clone();
        for (var i = 0; i < expected.Length; i++)
        {
            if (mask[i])
            {
                expected[i] = Add(expected[i], Operand);
            }
        }

        op.AddMasked(values, Operand, values, mask);

        Assert.That(values, Is.EqualTo(expected).AsCollection);
    }

    [Test]
    public void MaskedOperand_WithShortMask_ShouldThrow()
    {
        var op = CreateNumber();
        var src = CreateLeft();
        var result = new T[src.Length];

        Assert.Throws<ArgumentException>(() => op.AddMasked(src, Operand, result, new bool[src.Length - 1]));
    }

    [Test]
    public void Mask_WithDifferentLengths_ShouldThrow()
    {
        var op = CreateEquals();
        var left = CreateLeft();
        var right = CreateRight();
        var result = new bool[left.Length];

        Assert.Throws<ArgumentException>(() => op.Equals(left, WithoutLast(right), result));
        Assert.Throws<ArgumentException>(() => op.Equals(left, right, new bool[left.Length - 1]));
    }

    [Test]
    public void LargeSpans_ShouldMatchScalarAcrossChunkBoundaries()
    {
        const int count = 70_000;

        var equals = CreateEquals();
        var compare = CreateCompare();
        var number = CreateNumber();
        var leftTemplate = CreateLeft();
        var rightTemplate = CreateRight();
        var left = new T[count];
        var right = new T[count];
        for (var i = 0; i < count; i++)
        {
            left[i] = leftTemplate[i % leftTemplate.Length];
            right[i] = rightTemplate[i % rightTemplate.Length];
        }

        Assert.That(equals.EqualsAll(left, left), Is.True);
        Assert.That(equals.EqualsAll(left, right), Is.False);
        Assert.That(equals.EqualsAny(left, right), Is.True);
        Assert.That(compare.Compare(left, right), Is.EqualTo(ExpectedCompare(left, right)));

        var mask = CreateMask(count);
        var greater = new bool[count];
        compare.GreaterThan(left, right, greater);

        var result = CreateSentinelArray(count);
        number.AddMasked(left, Operand, result, mask);

        // Sampling keeps the test quick while still covering both sides of several worker chunk boundaries.
        for (var i = 0; i < count; i += 997)
        {
            Assert.That(greater[i], Is.EqualTo(IsGreaterThan(left[i], right[i])));
            Assert.That(result[i], Is.EqualTo(mask[i] ? Add(left[i], Operand) : Sentinel));
        }
    }

    [Test]
    public void Registry_ShouldResolveComparisonAndMaskedOperations()
    {
        Assert.That(SpanOperations.GetOperation<T, ISpanEquals<T>>(Mode), Is.Not.Null);
        Assert.That(SpanOperations.GetOperation<T, ISpanCompare<T>>(Mode), Is.Not.Null);
        Assert.That(SpanOperations.GetOperation<T, ISpanNumberOperation<T>>(Mode), Is.Not.Null);
    }

    private static int ExpectedCompare(T[] left, T[] right)
    {
        var length = Math.Min(left.Length, right.Length);
        for (var i = 0; i < length; i++)
        {
            var comparison = Compare(left[i], right[i]);
            if (comparison != 0)
            {
                return Math.Sign(comparison);
            }
        }

        return left.Length.CompareTo(right.Length);
    }

    private T[] CreateSentinelArray(int length)
    {
        var values = new T[length];
        for (var i = 0; i < values.Length; i++)
        {
            values[i] = Sentinel;
        }

        return values;
    }

    private void AssertMaskedOperand(MaskedOperandApply apply, Func<T, T, T> scalar)
    {
        var op = CreateNumber();
        var src = CreateLeft();
        var mask = CreateMask(src.Length);
        var result = CreateSentinelArray(src.Length);

        apply(op, src, result, Operand, mask);

        var expected = CreateSentinelArray(src.Length);
        for (var i = 0; i < src.Length; i++)
        {
            if (mask[i])
            {
                expected[i] = scalar(src[i], Operand);
            }
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }

    private void AssertMaskedPair(MaskedPairApply apply, Func<T, T, T> scalar)
    {
        var op = CreateNumber();
        var left = CreateLeft();
        var right = CreateRight();
        var mask = CreateMask(left.Length);
        var result = CreateSentinelArray(left.Length);

        apply(op, left, right, result, mask);

        var expected = CreateSentinelArray(left.Length);
        for (var i = 0; i < left.Length; i++)
        {
            if (mask[i])
            {
                expected[i] = scalar(left[i], right[i]);
            }
        }

        Assert.That(result, Is.EqualTo(expected).AsCollection);
    }
}

public abstract class IntComparisonTestsBase : ComparisonOperationTestsBase<int>
{
    protected override int[] CreateLeft() => [1, -2, 3, 0, 5, -6, 7, 8, -9, 10, 11, 12];

    protected override int[] CreateRight() => [1, 2, 3, 9, 5, -7, 7, 0, -9, 10, 12, 12];

    protected override int Operand => 3;

    protected override int Sentinel => 99;

    protected override int Add(int left, int right) => left + right;

    protected override int Subtract(int left, int right) => left - right;

    protected override int Multiply(int left, int right) => left * right;

    protected override int Divide(int left, int right) => left / right;

    protected override int Modulo(int left, int right) => left % right;
}

public abstract class UintComparisonTestsBase : ComparisonOperationTestsBase<uint>
{
    protected override uint[] CreateLeft() => [1u, 2u, 3u, 0u, 5u, 6u, 7u, 8u, 9u, 10u, 11u, 12u];

    protected override uint[] CreateRight() => [1u, 2u, 3u, 9u, 5u, 7u, 7u, 0u, 9u, 10u, 12u, 12u];

    protected override uint Operand => 3u;

    protected override uint Sentinel => 99u;

    protected override uint Add(uint left, uint right) => left + right;

    protected override uint Subtract(uint left, uint right) => left - right;

    protected override uint Multiply(uint left, uint right) => left * right;

    protected override uint Divide(uint left, uint right) => left / right;

    protected override uint Modulo(uint left, uint right) => left % right;
}

public abstract class LongComparisonTestsBase : ComparisonOperationTestsBase<long>
{
    protected override long[] CreateLeft() => [1L, -2L, 3L, 0L, 5L, -6L, 7L, 8L, -9L, 10L, 11L, 12L];

    protected override long[] CreateRight() => [1L, 2L, 3L, 9L, 5L, -7L, 7L, 0L, -9L, 10L, 12L, 12L];

    protected override long Operand => 3L;

    protected override long Sentinel => 99L;

    protected override long Add(long left, long right) => left + right;

    protected override long Subtract(long left, long right) => left - right;

    protected override long Multiply(long left, long right) => left * right;

    protected override long Divide(long left, long right) => left / right;

    protected override long Modulo(long left, long right) => left % right;
}

public abstract class UlongComparisonTestsBase : ComparisonOperationTestsBase<ulong>
{
    protected override ulong[] CreateLeft() => [1ul, 2ul, 3ul, 0ul, 5ul, 6ul, 7ul, 8ul, 9ul, 10ul, 11ul, 12ul];

    protected override ulong[] CreateRight() => [1ul, 2ul, 3ul, 9ul, 5ul, 7ul, 7ul, 0ul, 9ul, 10ul, 12ul, 12ul];

    protected override ulong Operand => 3ul;

    protected override ulong Sentinel => 99ul;

    protected override ulong Add(ulong left, ulong right) => left + right;

    protected override ulong Subtract(ulong left, ulong right) => left - right;

    protected override ulong Multiply(ulong left, ulong right) => left * right;

    protected override ulong Divide(ulong left, ulong right) => left / right;

    protected override ulong Modulo(ulong left, ulong right) => left % right;
}

public abstract class FloatComparisonTestsBase : ComparisonOperationTestsBase<float>
{
    protected override float[] CreateLeft() => [1.5f, -2.25f, 3f, 0f, 5.5f, -6.5f, 7f, 8.25f, -9f, 10f, 11.5f, 12f];

    protected override float[] CreateRight() => [1.5f, 2.25f, 3f, 9f, 5.5f, -7f, 7f, 0f, -9f, 10f, 12f, 12f];

    protected override float Operand => 2.5f;

    protected override float Sentinel => 99f;

    protected override float Add(float left, float right) => left + right;

    protected override float Subtract(float left, float right) => left - right;

    protected override float Multiply(float left, float right) => left * right;

    protected override float Divide(float left, float right) => left / right;

    protected override float Modulo(float left, float right) => left % right;

    [Test]
    public void EqualsMask_WithNaN_TreatsNaNAsEqual()
    {
        var op = CreateEquals();
        var mask = new bool[2];

        op.Equals([float.NaN, 1f], [float.NaN, float.NaN], mask);

        Assert.That(mask, Is.EqualTo(new[] { true, false }).AsCollection);
        Assert.That(op.EqualsAll([float.NaN, 1f], [float.NaN, 1f]), Is.True);
        Assert.That(op.EqualsAny([float.NaN], [float.NaN]), Is.True);
    }
}

public abstract class DoubleComparisonTestsBase : ComparisonOperationTestsBase<double>
{
    protected override double[] CreateLeft() => [1.5, -2.25, 3.0, 0.0, 5.5, -6.5, 7.0, 8.25, -9.0, 10.0, 11.5, 12.0];

    protected override double[] CreateRight() => [1.5, 2.25, 3.0, 9.0, 5.5, -7.0, 7.0, 0.0, -9.0, 10.0, 12.0, 12.0];

    protected override double Operand => 2.5;

    protected override double Sentinel => 99.0;

    protected override double Add(double left, double right) => left + right;

    protected override double Subtract(double left, double right) => left - right;

    protected override double Multiply(double left, double right) => left * right;

    protected override double Divide(double left, double right) => left / right;

    protected override double Modulo(double left, double right) => left % right;

    [Test]
    public void EqualsMask_WithNaN_TreatsNaNAsEqual()
    {
        var op = CreateEquals();
        var mask = new bool[2];

        op.Equals([double.NaN, 1d], [double.NaN, double.NaN], mask);

        Assert.That(mask, Is.EqualTo(new[] { true, false }).AsCollection);
        Assert.That(op.EqualsAll([double.NaN, 1d], [double.NaN, 1d]), Is.True);
        Assert.That(op.EqualsAny([double.NaN], [double.NaN]), Is.True);
    }
}

[TestFixture]
public class SerialIntComparisonTests : IntComparisonTestsBase
{
    private readonly SerialNumberOperation<int> operation = new();

    protected override ISpanEquals<int> CreateEquals() => operation;

    protected override ISpanCompare<int> CreateCompare() => operation;

    protected override ISpanNumberOperation<int> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Serial;
}

[TestFixture]
public class ParallelIntComparisonTests : IntComparisonTestsBase
{
    private readonly ParallelNumberOperation<int> operation = new();

    protected override ISpanEquals<int> CreateEquals() => operation;

    protected override ISpanCompare<int> CreateCompare() => operation;

    protected override ISpanNumberOperation<int> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel;
}

[TestFixture]
public class SimdIntComparisonTests : IntComparisonTestsBase
{
    private readonly SimdNumberOperation<int> operation = new();

    protected override ISpanEquals<int> CreateEquals() => operation;

    protected override ISpanCompare<int> CreateCompare() => operation;

    protected override ISpanNumberOperation<int> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Simd;
}

[TestFixture]
public class ParallelSimdIntComparisonTests : IntComparisonTestsBase
{
    private readonly ParallelSimdNumberOperation<int> operation = new();

    protected override ISpanEquals<int> CreateEquals() => operation;

    protected override ISpanCompare<int> CreateCompare() => operation;

    protected override ISpanNumberOperation<int> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel | IterationMode.Simd;
}

[TestFixture]
public class SerialUintComparisonTests : UintComparisonTestsBase
{
    private readonly SerialNumberOperation<uint> operation = new();

    protected override ISpanEquals<uint> CreateEquals() => operation;

    protected override ISpanCompare<uint> CreateCompare() => operation;

    protected override ISpanNumberOperation<uint> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Serial;
}

[TestFixture]
public class ParallelUintComparisonTests : UintComparisonTestsBase
{
    private readonly ParallelNumberOperation<uint> operation = new();

    protected override ISpanEquals<uint> CreateEquals() => operation;

    protected override ISpanCompare<uint> CreateCompare() => operation;

    protected override ISpanNumberOperation<uint> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel;
}

[TestFixture]
public class SimdUintComparisonTests : UintComparisonTestsBase
{
    private readonly SimdNumberOperation<uint> operation = new();

    protected override ISpanEquals<uint> CreateEquals() => operation;

    protected override ISpanCompare<uint> CreateCompare() => operation;

    protected override ISpanNumberOperation<uint> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Simd;
}

[TestFixture]
public class ParallelSimdUintComparisonTests : UintComparisonTestsBase
{
    private readonly ParallelSimdNumberOperation<uint> operation = new();

    protected override ISpanEquals<uint> CreateEquals() => operation;

    protected override ISpanCompare<uint> CreateCompare() => operation;

    protected override ISpanNumberOperation<uint> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel | IterationMode.Simd;
}

[TestFixture]
public class SerialLongComparisonTests : LongComparisonTestsBase
{
    private readonly SerialNumberOperation<long> operation = new();

    protected override ISpanEquals<long> CreateEquals() => operation;

    protected override ISpanCompare<long> CreateCompare() => operation;

    protected override ISpanNumberOperation<long> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Serial;
}

[TestFixture]
public class ParallelLongComparisonTests : LongComparisonTestsBase
{
    private readonly ParallelNumberOperation<long> operation = new();

    protected override ISpanEquals<long> CreateEquals() => operation;

    protected override ISpanCompare<long> CreateCompare() => operation;

    protected override ISpanNumberOperation<long> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel;
}

[TestFixture]
public class SimdLongComparisonTests : LongComparisonTestsBase
{
    private readonly SimdNumberOperation<long> operation = new();

    protected override ISpanEquals<long> CreateEquals() => operation;

    protected override ISpanCompare<long> CreateCompare() => operation;

    protected override ISpanNumberOperation<long> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Simd;
}

[TestFixture]
public class ParallelSimdLongComparisonTests : LongComparisonTestsBase
{
    private readonly ParallelSimdNumberOperation<long> operation = new();

    protected override ISpanEquals<long> CreateEquals() => operation;

    protected override ISpanCompare<long> CreateCompare() => operation;

    protected override ISpanNumberOperation<long> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel | IterationMode.Simd;
}

[TestFixture]
public class SerialUlongComparisonTests : UlongComparisonTestsBase
{
    private readonly SerialNumberOperation<ulong> operation = new();

    protected override ISpanEquals<ulong> CreateEquals() => operation;

    protected override ISpanCompare<ulong> CreateCompare() => operation;

    protected override ISpanNumberOperation<ulong> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Serial;
}

[TestFixture]
public class ParallelUlongComparisonTests : UlongComparisonTestsBase
{
    private readonly ParallelNumberOperation<ulong> operation = new();

    protected override ISpanEquals<ulong> CreateEquals() => operation;

    protected override ISpanCompare<ulong> CreateCompare() => operation;

    protected override ISpanNumberOperation<ulong> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel;
}

[TestFixture]
public class SimdUlongComparisonTests : UlongComparisonTestsBase
{
    private readonly SimdNumberOperation<ulong> operation = new();

    protected override ISpanEquals<ulong> CreateEquals() => operation;

    protected override ISpanCompare<ulong> CreateCompare() => operation;

    protected override ISpanNumberOperation<ulong> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Simd;
}

[TestFixture]
public class ParallelSimdUlongComparisonTests : UlongComparisonTestsBase
{
    private readonly ParallelSimdNumberOperation<ulong> operation = new();

    protected override ISpanEquals<ulong> CreateEquals() => operation;

    protected override ISpanCompare<ulong> CreateCompare() => operation;

    protected override ISpanNumberOperation<ulong> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel | IterationMode.Simd;
}

[TestFixture]
public class SerialFloatComparisonTests : FloatComparisonTestsBase
{
    private readonly SerialNumberOperation<float> operation = new();

    protected override ISpanEquals<float> CreateEquals() => operation;

    protected override ISpanCompare<float> CreateCompare() => operation;

    protected override ISpanNumberOperation<float> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Serial;
}

[TestFixture]
public class ParallelFloatComparisonTests : FloatComparisonTestsBase
{
    private readonly ParallelNumberOperation<float> operation = new();

    protected override ISpanEquals<float> CreateEquals() => operation;

    protected override ISpanCompare<float> CreateCompare() => operation;

    protected override ISpanNumberOperation<float> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel;
}

[TestFixture]
public class SimdFloatComparisonTests : FloatComparisonTestsBase
{
    private readonly SimdNumberOperation<float> operation = new();

    protected override ISpanEquals<float> CreateEquals() => operation;

    protected override ISpanCompare<float> CreateCompare() => operation;

    protected override ISpanNumberOperation<float> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Simd;
}

[TestFixture]
public class ParallelSimdFloatComparisonTests : FloatComparisonTestsBase
{
    private readonly ParallelSimdNumberOperation<float> operation = new();

    protected override ISpanEquals<float> CreateEquals() => operation;

    protected override ISpanCompare<float> CreateCompare() => operation;

    protected override ISpanNumberOperation<float> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel | IterationMode.Simd;
}

[TestFixture]
public class SerialDoubleComparisonTests : DoubleComparisonTestsBase
{
    private readonly SerialNumberOperation<double> operation = new();

    protected override ISpanEquals<double> CreateEquals() => operation;

    protected override ISpanCompare<double> CreateCompare() => operation;

    protected override ISpanNumberOperation<double> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Serial;
}

[TestFixture]
public class ParallelDoubleComparisonTests : DoubleComparisonTestsBase
{
    private readonly ParallelNumberOperation<double> operation = new();

    protected override ISpanEquals<double> CreateEquals() => operation;

    protected override ISpanCompare<double> CreateCompare() => operation;

    protected override ISpanNumberOperation<double> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel;
}

[TestFixture]
public class SimdDoubleComparisonTests : DoubleComparisonTestsBase
{
    private readonly SimdNumberOperation<double> operation = new();

    protected override ISpanEquals<double> CreateEquals() => operation;

    protected override ISpanCompare<double> CreateCompare() => operation;

    protected override ISpanNumberOperation<double> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Simd;
}

[TestFixture]
public class ParallelSimdDoubleComparisonTests : DoubleComparisonTestsBase
{
    private readonly ParallelSimdNumberOperation<double> operation = new();

    protected override ISpanEquals<double> CreateEquals() => operation;

    protected override ISpanCompare<double> CreateCompare() => operation;

    protected override ISpanNumberOperation<double> CreateNumber() => operation;

    protected override IterationMode Mode => IterationMode.Parallel | IterationMode.Simd;
}

[TestFixture]
public class SpanOperationsRegistrationTests
{
    private struct FrontMarker
    {
    }

    private sealed class MarkerOperation : ISpanOperation<FrontMarker>
    {
        public bool Supported => true;
    }

    [Test]
    public void RegisterSpanOperation_Front_IsResolvedBeforeEarlierRegistrations()
    {
        var earlier = new MarkerOperation();
        var front = new MarkerOperation();

        SpanOperations.RegisterSpanOperation(earlier, IterationMode.Serial);
        SpanOperations.RegisterSpanOperation(front, IterationMode.Serial, front: true);

        Assert.That(
            SpanOperations.GetOperation<FrontMarker, ISpanOperation<FrontMarker>>(IterationMode.Serial),
            Is.SameAs(front));
    }
}

#if NET8_0_OR_GREATER
[TestFixture]
public class SpanOperationAllocationTests
{
    [Test]
    public void ComparisonAndMaskedCalls_ShouldNotAllocatePerCall()
    {
        var serial = new SerialNumberOperation<int>();
        var simd = new SimdNumberOperation<int>();
        var parallel = new ParallelNumberOperation<int>();
        var parallelSimd = new ParallelSimdNumberOperation<int>();

        var left = new int[64];
        var right = new int[64];
        var result = new int[64];
        var mask = new bool[64];
        var comparisonResult = new int[64];
        for (var i = 0; i < left.Length; i++)
        {
            left[i] = i;
            right[i] = 63 - i;
            mask[i] = i % 3 == 0;
        }

        // Warm up JIT, static fields and the delegate caches before measuring.
        for (var i = 0; i < 16; i++)
        {
            serial.EqualsAll(left, right);
            simd.Equals(left, right, mask);
            simd.NotEquals(left, right, mask);
            simd.GreaterThan(left, right, mask);
            simd.GreaterThanOrEquals(left, right, mask);
            simd.LessThan(left, right, mask);
            simd.LessThanOrEquals(left, right, mask);
            simd.Compare(left, right, comparisonResult);
            simd.EqualsAll(left, right);
            simd.AddMasked(left, 1, result, mask);
            simd.MaxMasked(left, right, result, mask);
            parallel.Compare(left, right);
            parallel.Add(left, 1, result);
            parallelSimd.AddMasked(left, 1, result, mask);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++)
        {
            serial.EqualsAll(left, right);
            simd.Equals(left, right, mask);
            simd.NotEquals(left, right, mask);
            simd.GreaterThan(left, right, mask);
            simd.GreaterThanOrEquals(left, right, mask);
            simd.LessThan(left, right, mask);
            simd.LessThanOrEquals(left, right, mask);
            simd.Compare(left, right, comparisonResult);
            simd.EqualsAll(left, right);
            simd.AddMasked(left, 1, result, mask);
            simd.MaxMasked(left, right, result, mask);
            parallel.Compare(left, right);
            parallel.Add(left, 1, result);
            parallelSimd.AddMasked(left, 1, result, mask);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero);
    }
}
#endif

#if NET8_0_OR_GREATER
[TestFixture]
public class SpanOperationLargeAllocationTests
{
    [Test]
    public void ParallelComparisonCalls_ShouldNotAllocatePerCallAfterWarmUp()
    {
        const int count = 70_000;
        var parallel = new ParallelNumberOperation<int>();
        var left = new int[count];
        var right = new int[count];
        var result = new int[count];
        var mask = new bool[count];
        for (var i = 0; i < count; i++)
        {
            left[i] = i;
            right[i] = count - i;
            mask[i] = i % 3 == 0;
        }

        // The first dispatch rents worker state from the pools; measure only after that warm-up.
        parallel.EqualsAll(left, left);
        parallel.Compare(left, right);
        parallel.Add(left, 1, result);
        parallel.AddMasked(left, 1, result, mask);

        var before = GC.GetAllocatedBytesForCurrentThread();
        parallel.EqualsAll(left, left);
        var afterEquals = GC.GetAllocatedBytesForCurrentThread();
        parallel.Compare(left, right);
        var afterCompare = GC.GetAllocatedBytesForCurrentThread();
        parallel.Add(left, 1, result);
        var afterAdd = GC.GetAllocatedBytesForCurrentThread();
        parallel.AddMasked(left, 1, result, mask);
        var afterAddMasked = GC.GetAllocatedBytesForCurrentThread();

        TestContext.WriteLine(
            $"EqualsAll={afterEquals - before} Compare={afterCompare - afterEquals} " +
            $"Add={afterAdd - afterCompare} AddMasked={afterAddMasked - afterAdd}");

        var allocated = afterAddMasked - before;
        Assert.That(allocated, Is.Zero);
    }
}
#endif