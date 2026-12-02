using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Gubbins.Span;

/// <summary>
/// Whether a span operation may run a vector at a time.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Vector.IsHardwareAccelerated"/> is the runtime's own answer, and on its own it is the wrong one: a
/// runtime can report that it accelerates vectors while what it ships is the portable implementation of
/// <see cref="Vector{T}"/>, which runs slower than the scalar loop the operations fall back to. Unity's managed
/// runtimes report acceleration that way, so a build for Unity takes no vector at all.
/// </para>
/// <para>
/// That is a compile option and not a runtime guess, because it is a property of the build target: a Unity build
/// defines <c>UNITY</c>, the same symbol <c>Gubbins.Unsafe</c> reads, and this file follows it. Nothing here is
/// mutable, so the answer is one constant per build beside every operation that reads it.
/// </para>
/// </remarks>
public static class SpanVectors
{
    /// <summary>
    /// Whether a span operation may run a vector at a time.
    /// </summary>
    public static readonly bool Accelerated =
#if UNITY
        false;
#else
        Vector.IsHardwareAccelerated;
#endif
}

/// <summary>
/// Vector load/store helpers shared by the SIMD runners.
/// </summary>
internal static class SimdVector<T> where T : unmanaged
{
    /// <summary>
    /// The number of elements in one vector.
    /// </summary>
    public static readonly int Size = Vector<T>.Count;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector<T> Load(Span<T> span, int offset)
    {
#if NET5_0_OR_GREATER
        ref var reference = ref MemoryMarshal.GetReference(span);
        return Vector.LoadUnsafe(ref reference, (nuint)offset);
#else
        return new Vector<T>(span.Slice(offset, Size));
#endif
    }

#if NET10_0_OR_GREATER
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector<T> Load(ReadOnlySpan<T> span, int offset)
        => new(span.Slice(offset, Size));
#endif

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Store(Vector<T> vector, Span<T> span, int offset)
    {
#if NET5_0_OR_GREATER
        ref var reference = ref MemoryMarshal.GetReference(span);
        Vector.StoreUnsafe(vector, ref reference, (nuint)offset);
#else
        vector.CopyTo(span.Slice(offset, Size));
#endif
    }
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdNumberOperation<T> : ISpanNumberOperation<T>, ISpanEquals<T>, ISpanCompare<T> where T : unmanaged
{
    /// <inheritdoc/>
    public bool Supported => SpanVectors.Accelerated;

    private static readonly int vectorSize = Vector<T>.Count;

    private static readonly SerialNumberOperation<T> serial = new();

#if NET10_0_OR_GREATER
    /// <summary>An all-bits-set lane, which <see cref="Vector.ConditionalSelect{T}"/> reads as true.</summary>
    private static readonly T TrueLane = Vector.Equals(Vector<T>.Zero, Vector<T>.Zero)[0];
#endif

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector<T> Load(Span<T> span, int offset)
    {
#if NET5_0_OR_GREATER
        ref var reference = ref MemoryMarshal.GetReference(span);
        return Vector.LoadUnsafe(ref reference, (nuint)offset);
#else
        return new Vector<T>(span.Slice(offset, vectorSize));
#endif
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Store(Vector<T> vector, Span<T> span, int offset)
    {
#if NET5_0_OR_GREATER
        ref var reference = ref MemoryMarshal.GetReference(span);
        Vector.StoreUnsafe(vector, ref reference, (nuint)offset);
#else
        vector.CopyTo(span.Slice(offset, vectorSize));
#endif
    }

    // Each operation gets its own loop. Expressing the vector operation as a delegate blocks the JIT from
    // inlining the loop body, which dominates as soon as the data stops fitting in L1.
    /// <inheritdoc/>
    public void Add(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, AddKernel<T>>(src, operand, result, SpanExecution.Simd);

    /// <inheritdoc/>
    public void Subtract(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, SubtractKernel<T>>(src, operand, result, SpanExecution.Simd);

    /// <inheritdoc/>
    public void Multiply(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, MultiplyKernel<T>>(src, operand, result, SpanExecution.Simd);

    /// <inheritdoc/>
    public void Divide(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, DivideKernel<T>>(src, operand, result, SpanExecution.Simd);

    /// <inheritdoc/>
    public void Modulo(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, ModuloKernel<T>>(src, operand, result, SpanExecution.Simd);

    /// <inheritdoc />
    public void Max(Span<T> left, Span<T> right, Span<T> result) => SpanKernel.MapPair<T, MaxKernel<T>>(left, right, result, SpanExecution.Simd);

    public T GetMax(Span<T> span)
    {
        if (span.Length == 0)
            throw new ArgumentException("Span must not be empty");


        if (span.Length < Vector<T>.Count)
        {
            return FindMinScalar(span);
        }

        var accumulator = Load(span, 0);
        var processedCount = Vector<T>.Count;

        for (; processedCount <= span.Length - Vector<T>.Count; processedCount += Vector<T>.Count)
        {
            accumulator = Vector.Max(accumulator, Load(span, processedCount));
        }

        var min = ExtractMinFromVector(accumulator);
        for (var i = processedCount; i < span.Length; i++)
        {
            if (Operations<T>.GreaterThan(span[i], min))
                min = span[i];
        }

        return min;

        static T ExtractMinFromVector(Vector<T> vector)
        {
            Span<T> temp = stackalloc T[Vector<T>.Count];
            vector.CopyTo(temp);
            var max = temp[0];
            for (var i = 1; i < temp.Length; i++)
            {
                if (Operations<T>.GreaterThan(temp[i], max))
                {
                    max = temp[i];
                }
            }

            return max;
        }

        static T FindMinScalar(Span<T> span)
        {
            var max = span[0];
            for (var i = 1; i < span.Length; i++)
            {
                if (Operations<T>.GreaterThan(span[i], max))
                {
                    max = span[i];
                }
            }

            return max;
        }
    }

    /// <inheritdoc />
    public void Min(Span<T> left, Span<T> right, Span<T> result) => SpanKernel.MapPair<T, MinKernel<T>>(left, right, result, SpanExecution.Simd);

    public T GetMin(Span<T> span)
    {
        if (span.Length == 0)
            throw new ArgumentException("Span must not be empty");


        if (span.Length < Vector<T>.Count)
        {
            return FindMinScalar(span);
        }


        var accumulator = Load(span, 0);
        var processedCount = Vector<T>.Count;


        for (; processedCount <= span.Length - Vector<T>.Count; processedCount += Vector<T>.Count)
        {
            accumulator = Vector.Min(accumulator, Load(span, processedCount));
        }

        var min = ExtractMinFromVector(accumulator);
        for (var i = processedCount; i < span.Length; i++)
        {
            if (Operations<T>.LessThan(span[i], min))
                min = span[i];
        }

        return min;

        static T ExtractMinFromVector(Vector<T> vector)
        {
            Span<T> temp = stackalloc T[Vector<T>.Count];
            vector.CopyTo(temp);
            var min = temp[0];
            for (var i = 1; i < temp.Length; i++)
            {
                if (Operations<T>.LessThan(temp[i], min))
                {
                    min = temp[i];
                }
            }

            return min;
        }

        static T FindMinScalar(Span<T> span)
        {
            var min = span[0];
            for (var i = 1; i < span.Length; i++)
            {
                if (Operations<T>.LessThan(span[i], min))
                {
                    min = span[i];
                }
            }

            return min;
        }
    }

    /// <inheritdoc />
    public bool EqualsAll(ReadOnlySpan<T> left, ReadOnlySpan<T> right)
    {
#if NET10_0_OR_GREATER
        // Vector equality follows IEEE ==, so NaN never equals itself there, while EqualityComparer<float>.Default
        // (the scalar reference) treats NaN as equal. Keep both paths identical by staying scalar for floats.
        if (typeof(T) == typeof(float) || typeof(T) == typeof(double))
        {
            return serial.EqualsAll(left, right);
        }

        if (left.Length != right.Length)
        {
            return false;
        }

        var i = 0;
        var vectorEnd = left.Length - left.Length % vectorSize;
        for (; i < vectorEnd; i += vectorSize)
        {
            if (!Vector.EqualsAll(SimdVector<T>.Load(left, i), SimdVector<T>.Load(right, i)))
            {
                return false;
            }
        }

        for (; i < left.Length; i++)
        {
            if (!Operations<T>.Equals(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
#else
        return serial.EqualsAll(left, right);
#endif
    }

    /// <inheritdoc />
    public bool EqualsAny(ReadOnlySpan<T> left, ReadOnlySpan<T> right)
    {
#if NET10_0_OR_GREATER
        // See EqualsAll: IEEE vector equality and EqualityComparer<float>.Default disagree on NaN.
        if (typeof(T) == typeof(float) || typeof(T) == typeof(double))
        {
            return serial.EqualsAny(left, right);
        }

        var length = Math.Min(left.Length, right.Length);
        var i = 0;
        var vectorEnd = length - length % vectorSize;
        for (; i < vectorEnd; i += vectorSize)
        {
            if (Vector.EqualsAny(SimdVector<T>.Load(left, i), SimdVector<T>.Load(right, i)))
            {
                return true;
            }
        }

        for (; i < length; i++)
        {
            if (Operations<T>.Equals(left[i], right[i]))
            {
                return true;
            }
        }

        return false;
#else
        return serial.EqualsAny(left, right);
#endif
    }

    /// <inheritdoc />
    public int Compare(ReadOnlySpan<T> left, ReadOnlySpan<T> right) => serial.Compare(left, right);

    /// <inheritdoc />
    public void Compare(Span<T> left, Span<T> right, Span<int> result)
    {
#if NET10_0_OR_GREATER
        Operations<T>.ValidateCompare(left, right, result);

        Span<T> greater = stackalloc T[Vector<T>.Count];
        Span<T> less = stackalloc T[Vector<T>.Count];

        var i = 0;
        var vectorEnd = left.Length - left.Length % vectorSize;
        for (; i < vectorEnd; i += vectorSize)
        {
            var leftVector = Load(left, i);
            var rightVector = Load(right, i);
            Vector.GreaterThan(leftVector, rightVector).CopyTo(greater);
            Vector.LessThan(leftVector, rightVector).CopyTo(less);
            for (var j = 0; j < vectorSize; j++)
            {
                result[i + j] = IsLaneSet(greater[j]) ? 1 : IsLaneSet(less[j]) ? -1 : 0;
            }
        }

        for (; i < left.Length; i++)
        {
            result[i] = Operations<T>.LessThan(left[i], right[i]) ? -1 : Operations<T>.GreaterThan(left[i], right[i]) ? 1 : 0;
        }
#else
        serial.Compare(left, right, result);
#endif
    }

    /// <inheritdoc />
    public void Equals(Span<T> left, Span<T> right, Span<bool> result)
    {
#if NET10_0_OR_GREATER
        RunMaskEquals(left, right, result);
#else
        serial.Equals(left, right, result);
#endif
    }

    /// <inheritdoc />
    public void NotEquals(Span<T> left, Span<T> right, Span<bool> result)
    {
#if NET10_0_OR_GREATER
        RunMaskNotEquals(left, right, result);
#else
        serial.NotEquals(left, right, result);
#endif
    }

    /// <inheritdoc />
    public void GreaterThan(Span<T> left, Span<T> right, Span<bool> result)
    {
#if NET10_0_OR_GREATER
        RunMaskGreaterThan(left, right, result);
#else
        serial.GreaterThan(left, right, result);
#endif
    }

    /// <inheritdoc />
    public void GreaterThanOrEquals(Span<T> left, Span<T> right, Span<bool> result)
    {
#if NET10_0_OR_GREATER
        RunMaskGreaterThanOrEquals(left, right, result);
#else
        serial.GreaterThanOrEquals(left, right, result);
#endif
    }

    /// <inheritdoc />
    public void LessThan(Span<T> left, Span<T> right, Span<bool> result)
    {
#if NET10_0_OR_GREATER
        RunMaskLessThan(left, right, result);
#else
        serial.LessThan(left, right, result);
#endif
    }

    /// <inheritdoc />
    public void LessThanOrEquals(Span<T> left, Span<T> right, Span<bool> result)
    {
#if NET10_0_OR_GREATER
        RunMaskLessThanOrEquals(left, right, result);
#else
        serial.LessThanOrEquals(left, right, result);
#endif
    }

    /// <inheritdoc />
    public void AddMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, AddKernel<T>>(src, operand, result, mask, SpanExecution.Simd);

    /// <inheritdoc />
    public void SubtractMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, SubtractKernel<T>>(src, operand, result, mask, SpanExecution.Simd);

    /// <inheritdoc />
    public void MultiplyMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, MultiplyKernel<T>>(src, operand, result, mask, SpanExecution.Simd);

    /// <inheritdoc />
    public void DivideMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, DivideKernel<T>>(src, operand, result, mask, SpanExecution.Simd);

    /// <inheritdoc />
    public void ModuloMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, ModuloKernel<T>>(src, operand, result, mask, SpanExecution.Simd);

    /// <inheritdoc />
    public void MaxMasked(Span<T> left, Span<T> right, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapPairMasked<T, MaxKernel<T>>(left, right, result, mask, SpanExecution.Simd);

    /// <inheritdoc />
    public void MinMasked(Span<T> left, Span<T> right, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapPairMasked<T, MinKernel<T>>(left, right, result, mask, SpanExecution.Simd);

#if NET10_0_OR_GREATER
    private static void RunMaskEquals(Span<T> left, Span<T> right, Span<bool> result)
    {
        // IEEE vector equality and EqualityComparer<float>.Default disagree on NaN, so the equality masks stay
        // scalar for the floating-point types.
        if (typeof(T) == typeof(float) || typeof(T) == typeof(double))
        {
            serial.Equals(left, right, result);
            return;
        }

        RunMask(left, right, result, static (l, r) => Vector.Equals(l, r), static (l, r) => Operations<T>.Equals(l, r), invert: false);
    }

    private static void RunMaskNotEquals(Span<T> left, Span<T> right, Span<bool> result)
    {
        if (typeof(T) == typeof(float) || typeof(T) == typeof(double))
        {
            serial.NotEquals(left, right, result);
            return;
        }

        RunMask(left, right, result, static (l, r) => Vector.Equals(l, r), static (l, r) => Operations<T>.NotEquals(l, r), invert: true);
    }

    private static void RunMaskGreaterThan(Span<T> left, Span<T> right, Span<bool> result)
        => RunMask(left, right, result, static (l, r) => Vector.GreaterThan(l, r), static (l, r) => Operations<T>.GreaterThan(l, r), invert: false);

    private static void RunMaskGreaterThanOrEquals(Span<T> left, Span<T> right, Span<bool> result)
        => RunMask(left, right, result, static (l, r) => Vector.GreaterThanOrEqual(l, r), static (l, r) => Operations<T>.GreaterThanOrEquals(l, r), invert: false);

    private static void RunMaskLessThan(Span<T> left, Span<T> right, Span<bool> result)
        => RunMask(left, right, result, static (l, r) => Vector.LessThan(l, r), static (l, r) => Operations<T>.LessThan(l, r), invert: false);

    private static void RunMaskLessThanOrEquals(Span<T> left, Span<T> right, Span<bool> result)
        => RunMask(left, right, result, static (l, r) => Vector.LessThanOrEqual(l, r), static (l, r) => Operations<T>.LessThanOrEquals(l, r), invert: false);

    private static void RunMask(
        Span<T> left,
        Span<T> right,
        Span<bool> result,
        Func<Vector<T>, Vector<T>, Vector<T>> vectorCompare,
        Func<T, T, bool> scalarCompare,
        bool invert)
    {
        Operations<T>.ValidateMask(left, right, result);

        Span<T> buffer = stackalloc T[Vector<T>.Count];
        var i = 0;
        var vectorEnd = left.Length - left.Length % vectorSize;
        for (; i < vectorEnd; i += vectorSize)
        {
            vectorCompare(Load(left, i), Load(right, i)).CopyTo(buffer);
            for (var j = 0; j < vectorSize; j++)
            {
                result[i + j] = IsLaneSet(buffer[j]) ^ invert;
            }
        }

        for (; i < left.Length; i++)
        {
            result[i] = scalarCompare(left[i], right[i]);
        }
    }

    /// <summary>A comparison lane is all bits set when true, so anything but the default bit pattern means true.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsLaneSet(T lane) => !EqualityComparer<T>.Default.Equals(lane, default);
#endif
}

#if NET7_0_OR_GREATER
internal static class ShiftSpanRunner<T> where T : unmanaged
{
    /// <summary>
    /// The vector shift itself. Implemented by a struct and passed as a type parameter, not a delegate: a delegate
    /// call site is opaque to the JIT, which then cannot fold the shift into the loop.
    /// </summary>
    public interface IShiftOp
    {
        Vector<T> Apply(Vector<T> value, int count);
    }

    public delegate T ScalarShiftOp(T value, int count);

    private static readonly int vectorSize = Vector<T>.Count;

    public static void Run<TOp>(Span<T> src, int count, Span<T> result, ScalarShiftOp scalarOp, SpanExecution? execution = null)
        where TOp : struct, IShiftOp
    {
        var op = default(TOp);
        var i = 0;
        var length = execution?.UseVector == false ? -1 : src.Length - vectorSize;
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(src, i), count), result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = scalarOp(src[i], count);
        }
    }

    public static void RunMasked<TOp>(
        Span<T> src,
        int count,
        Span<T> result,
        ReadOnlySpan<bool> mask,
        ScalarShiftOp scalarOp,
        SpanExecution? execution = null)
        where TOp : struct, IShiftOp
    {
        Operations<T>.ValidateMaskedOperand(src, result, mask);

        var op = default(TOp);
        Span<T> buffer = stackalloc T[vectorSize];
        var i = 0;
        var length = execution?.UseVector == false ? -1 : src.Length - vectorSize;
        for (; i <= length; i += vectorSize)
        {
            op.Apply(SimdVector<T>.Load(src, i), count).CopyTo(buffer);
            for (var j = 0; j < vectorSize; j++)
            {
                if (mask[i + j])
                {
                    result[i + j] = buffer[j];
                }
            }
        }

        for (; i < src.Length; i++)
        {
            if (mask[i])
            {
                result[i] = scalarOp(src[i], count);
            }
        }
    }
}

/// <summary>
/// Vector shift kernels for <see cref="ShiftSpanRunner{T}"/>.
/// </summary>
internal static class SimdShiftOps
{
    public readonly struct IntShiftLeft : ShiftSpanRunner<int>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<int> Apply(Vector<int> value, int count) => Vector.ShiftLeft(value, count);
    }

    public readonly struct IntShiftRightArithmetic : ShiftSpanRunner<int>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<int> Apply(Vector<int> value, int count) => Vector.ShiftRightArithmetic(value, count);
    }

    public readonly struct LongShiftLeft : ShiftSpanRunner<long>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<long> Apply(Vector<long> value, int count) => Vector.ShiftLeft(value, count);
    }

    public readonly struct LongShiftRightArithmetic : ShiftSpanRunner<long>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<long> Apply(Vector<long> value, int count) => Vector.ShiftRightArithmetic(value, count);
    }

    public readonly struct UintShiftLeft : ShiftSpanRunner<uint>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<uint> Apply(Vector<uint> value, int count) => Vector.ShiftLeft(value, count);
    }

    public readonly struct UintShiftRightLogical : ShiftSpanRunner<uint>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<uint> Apply(Vector<uint> value, int count) => Vector.ShiftRightLogical(value, count);
    }

    public readonly struct UlongShiftLeft : ShiftSpanRunner<ulong>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<ulong> Apply(Vector<ulong> value, int count) => Vector.ShiftLeft(value, count);
    }

    public readonly struct UlongShiftRightLogical : ShiftSpanRunner<ulong>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<ulong> Apply(Vector<ulong> value, int count) => Vector.ShiftRightLogical(value, count);
    }
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdIntOperation : ISpanShift<int>
{
    /// <inheritdoc/>
    public bool Supported => SpanVectors.Accelerated;

    public void ShiftLeft(Span<int> src, int count, Span<int> result) =>
        ShiftSpanRunner<int>.Run<SimdShiftOps.IntShiftLeft>(src, count, result, static (v, c) => v << c);

    public void ShiftRight(Span<int> src, int count, Span<int> result) =>
        ShiftSpanRunner<int>.Run<SimdShiftOps.IntShiftRightArithmetic>(src, count, result, static (v, c) => v >> c);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<int>.RunMasked<SimdShiftOps.IntShiftLeft>(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<int>.RunMasked<SimdShiftOps.IntShiftRightArithmetic>(src, count, result, mask, static (v, c) => v >> c);
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdLongOperation : ISpanShift<long>
{
    /// <inheritdoc/>
    public bool Supported => SpanVectors.Accelerated;

    public void ShiftLeft(Span<long> src, int count, Span<long> result) =>
        ShiftSpanRunner<long>.Run<SimdShiftOps.LongShiftLeft>(src, count, result, static (v, c) => v << c);

    public void ShiftRight(Span<long> src, int count, Span<long> result) =>
        ShiftSpanRunner<long>.Run<SimdShiftOps.LongShiftRightArithmetic>(src, count, result, static (v, c) => v >> c);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<long>.RunMasked<SimdShiftOps.LongShiftLeft>(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<long>.RunMasked<SimdShiftOps.LongShiftRightArithmetic>(src, count, result, mask, static (v, c) => v >> c);
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdUintOperation : ISpanShift<uint>
{
    /// <inheritdoc/>
    public bool Supported => SpanVectors.Accelerated;

    public void ShiftLeft(Span<uint> src, int count, Span<uint> result) =>
        ShiftSpanRunner<uint>.Run<SimdShiftOps.UintShiftLeft>(src, count, result, static (v, c) => v << c);

    public void ShiftRight(Span<uint> src, int count, Span<uint> result) =>
        ShiftSpanRunner<uint>.Run<SimdShiftOps.UintShiftRightLogical>(src, count, result, static (v, c) => v >> c);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<uint>.RunMasked<SimdShiftOps.UintShiftLeft>(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<uint>.RunMasked<SimdShiftOps.UintShiftRightLogical>(src, count, result, mask, static (v, c) => v >> c);
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdUlongOperation : ISpanShift<ulong>
{
    /// <inheritdoc/>
    public bool Supported => SpanVectors.Accelerated;

    public void ShiftLeft(Span<ulong> src, int count, Span<ulong> result) =>
        ShiftSpanRunner<ulong>.Run<SimdShiftOps.UlongShiftLeft>(src, count, result, static (v, c) => v << c);

    public void ShiftRight(Span<ulong> src, int count, Span<ulong> result) =>
        ShiftSpanRunner<ulong>.Run<SimdShiftOps.UlongShiftRightLogical>(src, count, result, static (v, c) => v >> c);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<ulong>.RunMasked<SimdShiftOps.UlongShiftLeft>(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<ulong>.RunMasked<SimdShiftOps.UlongShiftRightLogical>(src, count, result, mask, static (v, c) => v >> c);
}
#endif

internal static class RealSpanRunner<T> where T : unmanaged
{
    /// <summary>
    /// A unary vector operation. Implemented by a struct and selected through <c>TOp</c>, not passed as a delegate:
    /// the body of a struct operation is visible to the JIT at the call site, so the hardware intrinsic (or the
    /// inlined kernel) is emitted instead of an indirect call per vector.
    /// </summary>
    public interface IUnaryOp
    {
        Vector<T> Apply(Vector<T> value);
    }

    /// <summary>
    /// A binary vector operation, selected through <c>TOp</c>.
    /// </summary>
    public interface IBinaryOp
    {
        Vector<T> Apply(Vector<T> left, Vector<T> right);
    }

    /// <summary>
    /// A ternary vector operation, selected through <c>TOp</c>.
    /// </summary>
    public interface ITernaryOp
    {
        Vector<T> Apply(Vector<T> a, Vector<T> b, Vector<T> c);
    }

    public delegate T UnaryScalarOp(T value);

    public delegate T BinaryScalarOp(T left, T right);

    public delegate T TernaryScalarOp(T a, T b, T c);

    private static readonly int vectorSize = Vector<T>.Count;

    public static unsafe void RunUnary<TOp>(Span<T> src, Span<T> result, UnaryScalarOp scalarOp, SpanExecution? execution = null)
        where TOp : struct, IUnaryOp
    {
        var useVector = execution?.UseVector != false;

        if (useVector && src.Length >= ParallelRange.CHUNKING_THRESHOLD)
        {
            var workers = ParallelRange.WorkersForBytes((long)src.Length * 2 * sizeof(T));

            if (workers > 1)
            {
                fixed (T* sourcePointer = src)
                fixed (T* resultPointer = result)
                {
                    ParallelRange.For(
                        src.Length,
                        workers,
                        new UnaryChunk(sourcePointer, resultPointer, scalarOp),
                        static (start, count, state) => RunUnaryRange<TOp>(
                            new Span<T>(state.Source + start, count),
                            new Span<T>(state.Result + start, count),
                            state.Scalar,
                            SpanExecution.Simd));

                    return;
                }
            }
        }

        RunUnaryRange<TOp>(src, result, scalarOp, useVector ? SpanExecution.Simd : SpanExecution.Serial);
    }

    /// <summary>
    /// Applies a unary vector operation over one range, on the calling thread.
    /// </summary>
    /// <typeparam name="TOp">The vector operation.</typeparam>
    /// <param name="src">The elements to read.</param>
    /// <param name="result">Where the results are written.</param>
    /// <param name="scalarOp">The scalar form the elements past the last whole vector take.</param>
    /// <param name="execution">How wide to step.</param>
    private static void RunUnaryRange<TOp>(Span<T> src, Span<T> result, UnaryScalarOp scalarOp, SpanExecution execution)
        where TOp : struct, IUnaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = execution.UseVector ? src.Length - vectorSize : -1;
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(src, i)), result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = scalarOp(src[i]);
        }
    }

    public static unsafe void RunBinary<TOp>(Span<T> left, Span<T> right, Span<T> result, BinaryScalarOp scalarOp, SpanExecution? execution = null)
        where TOp : struct, IBinaryOp
    {
        var useVector = execution?.UseVector != false;

        if (useVector && left.Length >= ParallelRange.CHUNKING_THRESHOLD)
        {
            var workers = ParallelRange.WorkersForBytes((long)left.Length * 3 * sizeof(T));

            if (workers > 1)
            {
                fixed (T* leftPointer = left)
                fixed (T* rightPointer = right)
                fixed (T* resultPointer = result)
                {
                    ParallelRange.For(
                        left.Length,
                        workers,
                        new BinaryChunk(leftPointer, rightPointer, resultPointer, scalarOp),
                        static (start, count, state) => RunBinaryRange<TOp>(
                            new Span<T>(state.Left + start, count),
                            new Span<T>(state.Right + start, count),
                            new Span<T>(state.Result + start, count),
                            state.Scalar,
                            SpanExecution.Simd));

                    return;
                }
            }
        }

        RunBinaryRange<TOp>(left, right, result, scalarOp, useVector ? SpanExecution.Simd : SpanExecution.Serial);
    }

    /// <summary>
    /// Applies a binary vector operation over one range, on the calling thread.
    /// </summary>
    /// <typeparam name="TOp">The vector operation.</typeparam>
    /// <param name="left">The left operands.</param>
    /// <param name="right">The right operands.</param>
    /// <param name="result">Where the results are written.</param>
    /// <param name="scalarOp">The scalar form the elements past the last whole vector take.</param>
    /// <param name="execution">How wide to step.</param>
    private static void RunBinaryRange<TOp>(Span<T> left, Span<T> right, Span<T> result, BinaryScalarOp scalarOp, SpanExecution execution)
        where TOp : struct, IBinaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = execution.UseVector ? left.Length - vectorSize : -1;
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(left, i), SimdVector<T>.Load(right, i)), result, i);
        }

        for (; i < left.Length; i++)
        {
            result[i] = scalarOp(left[i], right[i]);
        }
    }

    /// <summary>
    /// One slice of a unary real pass, held as addresses because a span cannot cross a thread boundary.
    /// </summary>
    private readonly unsafe struct UnaryChunk(T* source, T* result, UnaryScalarOp scalar)
    {
        public readonly T*  Source = source;
        public readonly T*  Result = result;
        public readonly UnaryScalarOp Scalar = scalar;
    }

    /// <summary>
    /// One slice of a binary real pass, held as addresses because a span cannot cross a thread boundary.
    /// </summary>
    private readonly unsafe struct BinaryChunk(T* left, T* right, T* result, BinaryScalarOp scalar)
    {
        public readonly T*  Left   = left;
        public readonly T*  Right  = right;
        public readonly T*  Result = result;
        public readonly BinaryScalarOp Scalar = scalar;
    }

    public static void RunBinaryRightScalar<TOp>(Span<T> left, T right, Span<T> result, BinaryScalarOp scalarOp, SpanExecution? execution = null)
        where TOp : struct, IBinaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = execution?.UseVector == false ? -1 : left.Length - vectorSize;
        var vb = new Vector<T>(right);
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(left, i), vb), result, i);
        }

        for (; i < left.Length; i++)
        {
            result[i] = scalarOp(left[i], right);
        }
    }

    public static void RunTernary<TOp>(Span<T> a, Span<T> b, Span<T> c, Span<T> result, TernaryScalarOp scalarOp, SpanExecution? execution = null)
        where TOp : struct, ITernaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = execution?.UseVector == false ? -1 : a.Length - vectorSize;
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(a, i), SimdVector<T>.Load(b, i), SimdVector<T>.Load(c, i)), result, i);
        }

        for (; i < a.Length; i++)
        {
            result[i] = scalarOp(a[i], b[i], c[i]);
        }
    }

    public static void RunTernaryMiddleScalar<TOp>(Span<T> a, T b, Span<T> c, Span<T> result, TernaryScalarOp scalarOp, SpanExecution? execution = null)
        where TOp : struct, ITernaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = execution?.UseVector == false ? -1 : a.Length - vectorSize;
        var vb = new Vector<T>(b);
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(a, i), vb, SimdVector<T>.Load(c, i)), result, i);
        }

        for (; i < a.Length; i++)
        {
            result[i] = scalarOp(a[i], b, c[i]);
        }
    }

    public static void RunUnaryWithTwoScalars<TOp>(Span<T> src, T b, T c, Span<T> result, TernaryScalarOp scalarOp, SpanExecution? execution = null)
        where TOp : struct, ITernaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = execution?.UseVector == false ? -1 : src.Length - vectorSize;
        var vb = new Vector<T>(b);
        var vc = new Vector<T>(c);
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(src, i), vb, vc), result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = scalarOp(src[i], b, c);
        }
    }
}

/// <summary>
/// Vector kernels for <see cref="RealSpanRunner{T}"/> over <c>float</c>.
/// </summary>
/// <remarks>
/// Each kernel is a struct that the runner selects through a generic type parameter. That keeps the call direct, so
/// the JIT sees the intrinsic call site and can emit it (or inline the kernel) inside the loop. Passing the same call
/// as a delegate instead forces an indirect call per vector and hides the intrinsic, which costs more than the vector
/// operation saves.
/// </remarks>
internal static class SimdFloatOps
{
    /// <summary>
    /// Square root.
    /// </summary>
    public readonly struct Sqrt : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => Vector.SquareRoot(value);
    }

    /// <summary>
    /// Round towards positive infinity.
    /// </summary>
    public readonly struct Ceiling : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Ceiling(value);
    }

    /// <summary>
    /// Round towards negative infinity.
    /// </summary>
    public readonly struct Floor : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Floor(value);
    }

    /// <summary>
    /// Round to the nearest integer.
    /// </summary>
    public readonly struct Round : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Round(value);
    }

    /// <summary>
    /// Round towards zero.
    /// </summary>
    public readonly struct Truncate : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Truncate(value);
    }

    /// <summary>
    /// Exponential.
    /// </summary>
    public readonly struct Exp : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Exp(value);
    }

    /// <summary>
    /// Natural logarithm.
    /// </summary>
    public readonly struct Log : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Log(value);
    }

    /// <summary>
    /// Sine.
    /// </summary>
    public readonly struct Sin : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Sin(value);
    }

    /// <summary>
    /// Cosine.
    /// </summary>
    public readonly struct Cos : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Cos(value);
    }

    /// <summary>
    /// Tangent.
    /// </summary>
    public readonly struct Tan : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Tan(value);
    }

    /// <summary>
    /// Hyperbolic sine.
    /// </summary>
    public readonly struct Sinh : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Sinh(value);
    }

    /// <summary>
    /// Hyperbolic cosine.
    /// </summary>
    public readonly struct Cosh : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Cosh(value);
    }

    /// <summary>
    /// Hyperbolic tangent.
    /// </summary>
    public readonly struct Tanh : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Tanh(value);
    }

    /// <summary>
    /// Inverse sine.
    /// </summary>
    public readonly struct Asin : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Asin(value);
    }

    /// <summary>
    /// Inverse cosine.
    /// </summary>
    public readonly struct Acos : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Acos(value);
    }

    /// <summary>
    /// Inverse tangent.
    /// </summary>
    public readonly struct Atan : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Atan(value);
    }

    /// <summary>
    /// Inverse hyperbolic sine.
    /// </summary>
    public readonly struct Asinh : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Asinh(value);
    }

    /// <summary>
    /// Inverse hyperbolic cosine.
    /// </summary>
    public readonly struct Acosh : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Acosh(value);
    }

    /// <summary>
    /// Inverse hyperbolic tangent.
    /// </summary>
    public readonly struct Atanh : RealSpanRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Atanh(value);
    }

    /// <summary>
    /// Hypotenuse.
    /// </summary>
    public readonly struct Hypot : RealSpanRunner<float>.IBinaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> left, Vector<float> right) => VectorMath.Hypot(left, right);
    }

    /// <summary>
    /// Power.
    /// </summary>
    public readonly struct Pow : RealSpanRunner<float>.IBinaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> left, Vector<float> right) => VectorMath.Pow(left, right);
    }

    /// <summary>
    /// Clamp between the second and third operands.
    /// </summary>
    public readonly struct Clamp : RealSpanRunner<float>.ITernaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> a, Vector<float> b, Vector<float> c) => VectorMath.Clamp(a, b, c);
    }

    /// <summary>
    /// Linear interpolation.
    /// </summary>
    public readonly struct Lerp : RealSpanRunner<float>.ITernaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> a, Vector<float> b, Vector<float> c) => VectorMath.Lerp(a, b, c);
    }
}

/// <summary>
/// Vector kernels for <see cref="RealSpanRunner{T}"/> over <c>double</c>.
/// </summary>
/// <remarks>
/// See <see cref="SimdFloatOps"/> for why these are structs selected through a type parameter.
/// </remarks>
internal static class SimdDoubleOps
{
    /// <summary>
    /// Square root.
    /// </summary>
    public readonly struct Sqrt : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => Vector.SquareRoot(value);
    }

    /// <summary>
    /// Round towards positive infinity.
    /// </summary>
    public readonly struct Ceiling : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Ceiling(value);
    }

    /// <summary>
    /// Round towards negative infinity.
    /// </summary>
    public readonly struct Floor : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Floor(value);
    }

    /// <summary>
    /// Round to the nearest integer.
    /// </summary>
    public readonly struct Round : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Round(value);
    }

    /// <summary>
    /// Round towards zero.
    /// </summary>
    public readonly struct Truncate : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Truncate(value);
    }

    /// <summary>
    /// Exponential.
    /// </summary>
    public readonly struct Exp : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Exp(value);
    }

    /// <summary>
    /// Natural logarithm.
    /// </summary>
    public readonly struct Log : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Log(value);
    }

    /// <summary>
    /// Sine.
    /// </summary>
    public readonly struct Sin : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Sin(value);
    }

    /// <summary>
    /// Cosine.
    /// </summary>
    public readonly struct Cos : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Cos(value);
    }

    /// <summary>
    /// Tangent.
    /// </summary>
    public readonly struct Tan : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Tan(value);
    }

    /// <summary>
    /// Hyperbolic sine.
    /// </summary>
    public readonly struct Sinh : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Sinh(value);
    }

    /// <summary>
    /// Hyperbolic cosine.
    /// </summary>
    public readonly struct Cosh : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Cosh(value);
    }

    /// <summary>
    /// Hyperbolic tangent.
    /// </summary>
    public readonly struct Tanh : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Tanh(value);
    }

    /// <summary>
    /// Inverse sine.
    /// </summary>
    public readonly struct Asin : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Asin(value);
    }

    /// <summary>
    /// Inverse cosine.
    /// </summary>
    public readonly struct Acos : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Acos(value);
    }

    /// <summary>
    /// Inverse tangent.
    /// </summary>
    public readonly struct Atan : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Atan(value);
    }

    /// <summary>
    /// Inverse hyperbolic sine.
    /// </summary>
    public readonly struct Asinh : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Asinh(value);
    }

    /// <summary>
    /// Inverse hyperbolic cosine.
    /// </summary>
    public readonly struct Acosh : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Acosh(value);
    }

    /// <summary>
    /// Inverse hyperbolic tangent.
    /// </summary>
    public readonly struct Atanh : RealSpanRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Atanh(value);
    }

    /// <summary>
    /// Hypotenuse.
    /// </summary>
    public readonly struct Hypot : RealSpanRunner<double>.IBinaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> left, Vector<double> right) => VectorMath.Hypot(left, right);
    }

    /// <summary>
    /// Power.
    /// </summary>
    public readonly struct Pow : RealSpanRunner<double>.IBinaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> left, Vector<double> right) => VectorMath.Pow(left, right);
    }

    /// <summary>
    /// Clamp between the second and third operands.
    /// </summary>
    public readonly struct Clamp : RealSpanRunner<double>.ITernaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> a, Vector<double> b, Vector<double> c) => VectorMath.Clamp(a, b, c);
    }

    /// <summary>
    /// Linear interpolation.
    /// </summary>
    public readonly struct Lerp : RealSpanRunner<double>.ITernaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> a, Vector<double> b, Vector<double> c) => VectorMath.Lerp(a, b, c);
    }
}

internal static class SimdFloatRunner
{
    private static readonly int vectorSize = Vector<float>.Count;

    public static void ApplySqrt(Span<float> values, int count)
    {
        var i = 0;
        var simdLength = count - count % vectorSize;
        for (; i < simdLength; i += vectorSize)
        {
            SimdVector<float>.Store(Vector.SquareRoot(SimdVector<float>.Load(values, i)), values, i);
        }

        for (; i < count; i++)
        {
            values[i] = MathF.Sqrt(values[i]);
        }
    }
}

internal static class SimdPackedFloatRunner
{
    public static void SumGroups(ReadOnlySpan<float> source, Span<float> destination, int groupSize, int groupCount)
    {
        for (var group = 0; group < groupCount; group++)
        {
            var offset = group * groupSize;
            var sum = 0f;
            for (var lane = 0; lane < groupSize; lane++)
            {
                sum += source[offset + lane];
            }

            destination[group] = sum;
        }
    }

    public static void ExpandGroups(ReadOnlySpan<float> source, Span<float> destination, int groupSize, int groupCount)
    {
        for (var group = 0; group < groupCount; group++)
        {
            var value = source[group];
            var offset = group * groupSize;
            for (var lane = 0; lane < groupSize; lane++)
            {
                destination[offset + lane] = value;
            }
        }
    }

    public static Vector<int> BuildNegativeMask(ReadOnlySpan<float> values, int groupSize, int groupCount)
    {
        Span<int> expanded = stackalloc int[Vector<int>.Count];
        for (var group = 0; group < groupCount; group++)
        {
            var maskValue = values[group] < 0f ? -1 : 0;
            var offset = group * groupSize;
            for (var lane = 0; lane < groupSize; lane++)
            {
                expanded[offset + lane] = maskValue;
            }
        }

        return new Vector<int>(expanded);
    }
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdFloatOperation : ISpanRealOperation<float>
{
    public bool Supported => SpanVectors.Accelerated;

    public void Sqrt(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Sqrt>(src, result, MathF.Sqrt);

    public void Ceiling(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Ceiling>(src, result, MathF.Ceiling);

    public void Floor(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Floor>(src, result, MathF.Floor);

    public void Clamp(Span<float> src, Span<float> min, Span<float> max, Span<float> result) =>
        RealSpanRunner<float>.RunTernary<SimdFloatOps.Clamp>(src, min, max, result, static (v, mn, mx) => MathF.Min(MathF.Max(v, mn), mx));

    public void Clamp(Span<float> src, float min, float max, Span<float> result) =>
        RealSpanRunner<float>.RunUnaryWithTwoScalars<SimdFloatOps.Clamp>(src, min, max, result, static (v, mn, mx) => MathF.Min(MathF.Max(v, mn), mx));

    public void Lerp(Span<float> x, Span<float> y, Span<float> amount, Span<float> result) =>
        RealSpanRunner<float>.RunTernary<SimdFloatOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t);

    public void Lerp(Span<float> x, float y, Span<float> amount, Span<float> result) =>
        RealSpanRunner<float>.RunTernaryMiddleScalar<SimdFloatOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t);

    public void Hypot(Span<float> x, Span<float> y, Span<float> result) =>
        RealSpanRunner<float>.RunBinary<SimdFloatOps.Hypot>(x, y, result, static (a, b) => MathF.Sqrt(a * a + b * b));

    public void Hypot(Span<float> x, float y, Span<float> result) =>
        RealSpanRunner<float>.RunBinaryRightScalar<SimdFloatOps.Hypot>(x, y, result, static (a, b) => MathF.Sqrt(a * a + b * b));

    public void Pow(Span<float> src, float exponent, Span<float> result) =>
        RealSpanRunner<float>.RunBinaryRightScalar<SimdFloatOps.Pow>(src, exponent, result, MathF.Pow);

    public void Pow(Span<float> src, Span<float> exponent, Span<float> result) =>
        RealSpanRunner<float>.RunBinary<SimdFloatOps.Pow>(src, exponent, result, MathF.Pow);

    public void Round(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Round>(src, result, MathF.Round);

    public void Exp(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Exp>(src, result, MathF.Exp);

    public void Log(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Log>(src, result, MathF.Log);

    public void Truncate(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Truncate>(src, result, MathF.Truncate);

    public void Sin(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Sin>(src, result, MathF.Sin);

    public void Cos(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Cos>(src, result, MathF.Cos);

    public void Tan(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Tan>(src, result, MathF.Tan);

    public void Sinh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Sinh>(src, result, MathF.Sinh);

    public void Cosh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Cosh>(src, result, MathF.Cosh);

    public void Tanh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Tanh>(src, result, MathF.Tanh);

    public void Asin(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Asin>(src, result, MathF.Asin);

    public void Acos(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Acos>(src, result, MathF.Acos);

    public void Atan(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Atan>(src, result, MathF.Atan);

    public void Asinh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Asinh>(src, result, MathF.Asinh);

    public void Acosh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Acosh>(src, result, MathF.Acosh);

    public void Atanh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Atanh>(src, result, MathF.Atanh);
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdDoubleOperation : ISpanRealOperation<double>
{
    public bool Supported => SpanVectors.Accelerated;

    public void Sqrt(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Sqrt>(src, result, Math.Sqrt);

    public void Ceiling(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Ceiling>(src, result, Math.Ceiling);

    public void Floor(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Floor>(src, result, Math.Floor);

    public void Clamp(Span<double> src, Span<double> min, Span<double> max, Span<double> result) =>
        RealSpanRunner<double>.RunTernary<SimdDoubleOps.Clamp>(src, min, max, result, Math.Clamp);

    public void Clamp(Span<double> src, double min, double max, Span<double> result) =>
        RealSpanRunner<double>.RunUnaryWithTwoScalars<SimdDoubleOps.Clamp>(src, min, max, result, Math.Clamp);

    public void Lerp(Span<double> x, Span<double> y, Span<double> amount, Span<double> result) =>
        RealSpanRunner<double>.RunTernary<SimdDoubleOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t);

    public void Lerp(Span<double> x, double y, Span<double> amount, Span<double> result) =>
        RealSpanRunner<double>.RunTernaryMiddleScalar<SimdDoubleOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t);

    public void Hypot(Span<double> x, Span<double> y, Span<double> result) =>
        RealSpanRunner<double>.RunBinary<SimdDoubleOps.Hypot>(x, y, result, static (a, b) => Math.Sqrt(a * a + b * b));

    public void Hypot(Span<double> x, double y, Span<double> result) =>
        RealSpanRunner<double>.RunBinaryRightScalar<SimdDoubleOps.Hypot>(x, y, result, static (a, b) => Math.Sqrt(a * a + b * b));

    public void Pow(Span<double> src, double exponent, Span<double> result) =>
        RealSpanRunner<double>.RunBinaryRightScalar<SimdDoubleOps.Pow>(src, exponent, result, Math.Pow);

    public void Pow(Span<double> src, Span<double> exponent, Span<double> result) =>
        RealSpanRunner<double>.RunBinary<SimdDoubleOps.Pow>(src, exponent, result, Math.Pow);

    public void Round(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Round>(src, result, Math.Round);

    public void Exp(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Exp>(src, result, Math.Exp);

    public void Log(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Log>(src, result, Math.Log);

    public void Truncate(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Truncate>(src, result, Math.Truncate);

    public void Sin(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Sin>(src, result, Math.Sin);

    public void Cos(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Cos>(src, result, Math.Cos);

    public void Tan(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Tan>(src, result, Math.Tan);

    public void Sinh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Sinh>(src, result, Math.Sinh);

    public void Cosh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Cosh>(src, result, Math.Cosh);

    public void Tanh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Tanh>(src, result, Math.Tanh);

    public void Asin(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Asin>(src, result, Math.Asin);

    public void Acos(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Acos>(src, result, Math.Acos);

    public void Atan(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Atan>(src, result, Math.Atan);

    public void Asinh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Asinh>(src, result, Math.Asinh);

    public void Acosh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Acosh>(src, result, Math.Acosh);

    public void Atanh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Atanh>(src, result, Math.Atanh);
}

internal sealed class SimdVector2Operation : ISpanVectorOperation<Vector2>
{
    private static readonly int floatVectorSize  = Vector<float>.Count;
    private static readonly int vector2BatchSize = Vector<float>.Count / 2;

    public bool Supported => SpanVectors.Accelerated;

    private static readonly SerialVector2Operation serial2 = new();

    public void Dot(Span<Vector2> left, Span<Vector2> right, Span<Vector2> result) => serial2.Dot(left, right, result);

    public void Cross(Span<Vector2> left, Span<Vector2> right, Span<Vector2> result) => serial2.Cross(left, right, result);

    public void Normalize(Span<Vector2> src, Span<Vector2> result) => serial2.Normalize(src, result);

    public void Angle(Span<Vector2> left, Span<Vector2> right, Span<float> result)
    {
        var leftValues = MemoryMarshal.Cast<Vector2, float>(left);
        var rightValues = MemoryMarshal.Cast<Vector2, float>(right);
        var i = 0;
        var simdLength = left.Length - left.Length % vector2BatchSize;
        Span<float> pairBuffer = stackalloc float[floatVectorSize];
        Span<float> dotPairs = stackalloc float[vector2BatchSize];
        Span<float> leftLengths = stackalloc float[vector2BatchSize];
        Span<float> rightLengths = stackalloc float[vector2BatchSize];
        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var vl = new Vector<float>(leftValues.Slice(offset, floatVectorSize));
            var vr = new Vector<float>(rightValues.Slice(offset, floatVectorSize));

            (vl * vr).CopyTo(pairBuffer);
            SimdPackedFloatRunner.SumGroups(pairBuffer, dotPairs, 2, vector2BatchSize);

            (vl * vl).CopyTo(pairBuffer);
            SimdPackedFloatRunner.SumGroups(pairBuffer, leftLengths, 2, vector2BatchSize);

            (vr * vr).CopyTo(pairBuffer);
            SimdPackedFloatRunner.SumGroups(pairBuffer, rightLengths, 2, vector2BatchSize);

            for (var pair = 0; pair < vector2BatchSize; pair++)
            {
                var denominator = MathF.Sqrt(leftLengths[pair]) * MathF.Sqrt(rightLengths[pair]);
                result[i + pair] = denominator <= 0f
                    ? 0f
                    : MathF.Acos(Math.Clamp(dotPairs[pair] / denominator, -1f, 1f));
            }
        }

        for (; i < left.Length; i++)
        {
            var l = left[i];
            var r = right[i];
            var denominator = l.Length() * r.Length();
            if (denominator <= 0f)
            {
                result[i] = 0f;
                continue;
            }

            var dot = Vector2.Dot(l, r) / denominator;
            result[i] = MathF.Acos(Math.Clamp(dot, -1f, 1f));
        }
    }

    public void Reflect(Span<Vector2> src, Span<Vector2> normal, Span<Vector2> result) => serial2.Reflect(src, normal, result);

    public void Refract(Span<Vector2> src, Span<Vector2> normal, Vector2 eta, Span<Vector2> result) => serial2.Refract(src, normal, eta, result);

    public void MoveTowards(Span<Vector2> src, Span<Vector2> target, Span<float> maxDistanceDelta, Span<Vector2> result) => serial2.MoveTowards(src, target, maxDistanceDelta, result);

    public void Length(Span<Vector2> src, Span<float> result)
    {
        LengthSquared(src, result);

        SimdFloatRunner.ApplySqrt(result, src.Length);
    }

    public void LengthSquared(Span<Vector2> src, Span<float> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector2, float>(src);
        var i = 0;
        var simdLength = src.Length - src.Length % vector2BatchSize;
        Span<float> sqrBuffer = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var va = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            (va * va).CopyTo(sqrBuffer);

            SimdPackedFloatRunner.SumGroups(sqrBuffer, result.Slice(i, vector2BatchSize), 2, vector2BatchSize);
        }

        for (; i < src.Length; i++)
        {
            result[i] = src[i].LengthSquared();
        }
    }

    public void Distance(Span<Vector2> left, Span<Vector2> right, Span<float> result)
    {
        DistanceSquared(left, right, result);

        SimdFloatRunner.ApplySqrt(result, left.Length);
    }

    public void DistanceSquared(Span<Vector2> left, Span<Vector2> right, Span<float> result)
    {
        var leftValues = MemoryMarshal.Cast<Vector2, float>(left);
        var rightValues = MemoryMarshal.Cast<Vector2, float>(right);
        var i = 0;
        var simdLength = left.Length - left.Length % vector2BatchSize;
        Span<float> sqrBuffer = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var va = new Vector<float>(leftValues.Slice(offset, floatVectorSize));
            var vb = new Vector<float>(rightValues.Slice(offset, floatVectorSize));
            var vd = va - vb;
            (vd * vd).CopyTo(sqrBuffer);

            SimdPackedFloatRunner.SumGroups(sqrBuffer, result.Slice(i, vector2BatchSize), 2, vector2BatchSize);
        }

        for (; i < left.Length; i++)
        {
            result[i] = Vector2.DistanceSquared(left[i], right[i]);
        }
    }

    public void FaceForward(Span<Vector2> src, Span<Vector2> normal, Span<float> incident, Span<Vector2> result) => serial2.FaceForward(src, normal, incident, result);

    public void FaceForward(Span<Vector2> src, Span<Vector2> normal, Span<Vector2> result) => serial2.FaceForward(src, normal, result);

    private static void WriteReplicatedScalars(ReadOnlySpan<float> source, Span<Vector2> destination, int startIndex, int count)
    {
        for (var pair = 0; pair < count; pair++)
        {
            var value = source[pair];
            destination[startIndex + pair] = new Vector2(value, value);
        }
    }
}

internal sealed class SimdVector3Operation : ISpanVectorOperation<Vector3>
{
    private static readonly int batchSize = Vector<float>.Count;

    public bool Supported => SpanVectors.Accelerated;

    private static readonly SerialVector3Operation serial3 = new();

    public void Dot(Span<Vector3> left, Span<Vector3> right, Span<Vector3> result) => serial3.Dot(left, right, result);

    public void Cross(Span<Vector3> left, Span<Vector3> right, Span<Vector3> result) => serial3.Cross(left, right, result);

    public void Normalize(Span<Vector3> src, Span<Vector3> result) => serial3.Normalize(src, result);

    public void Angle(Span<Vector3> left, Span<Vector3> right, Span<float> result)
    {
        var i = 0;
        var simdLength = left.Length - left.Length % batchSize;
        Span<float> lx = stackalloc float[batchSize];
        Span<float> ly = stackalloc float[batchSize];
        Span<float> lz = stackalloc float[batchSize];
        Span<float> rx = stackalloc float[batchSize];
        Span<float> ry = stackalloc float[batchSize];
        Span<float> rz = stackalloc float[batchSize];
        Span<float> dots = stackalloc float[batchSize];
        Span<float> leftLengths = stackalloc float[batchSize];
        Span<float> rightLengths = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(left, i, lx, ly, lz, batchSize);
            Gather(right, i, rx, ry, rz, batchSize);

            var vlx = new Vector<float>(lx);
            var vly = new Vector<float>(ly);
            var vlz = new Vector<float>(lz);
            var vrx = new Vector<float>(rx);
            var vry = new Vector<float>(ry);
            var vrz = new Vector<float>(rz);

            (vlx * vrx + vly * vry + vlz * vrz).CopyTo(dots);
            Vector.SquareRoot(vlx * vlx + vly * vly + vlz * vlz).CopyTo(leftLengths);
            Vector.SquareRoot(vrx * vrx + vry * vry + vrz * vrz).CopyTo(rightLengths);

            for (var lane = 0; lane < batchSize; lane++)
            {
                var denominator = leftLengths[lane] * rightLengths[lane];
                result[i + lane] = denominator <= 0f
                    ? 0f
                    : MathF.Acos(Math.Clamp(dots[lane] / denominator, -1f, 1f));
            }
        }

        for (; i < left.Length; i++)
        {
            var l = left[i];
            var r = right[i];
            var denominator = l.Length() * r.Length();
            result[i] = denominator <= 0f ? 0f : MathF.Acos(Math.Clamp(Vector3.Dot(l, r) / denominator, -1f, 1f));
        }
    }

    public void Reflect(Span<Vector3> src, Span<Vector3> normal, Span<Vector3> result) => serial3.Reflect(src, normal, result);

    public void Refract(Span<Vector3> src, Span<Vector3> normal, Vector3 eta, Span<Vector3> result) => serial3.Refract(src, normal, eta, result);

    public void MoveTowards(Span<Vector3> src, Span<Vector3> target, Span<float> maxDistanceDelta, Span<Vector3> result) => serial3.MoveTowards(src, target, maxDistanceDelta, result);

    public void Length(Span<Vector3> src, Span<float> result)
    {
        LengthSquared(src, result);

        SimdFloatRunner.ApplySqrt(result, src.Length);
    }

    public void LengthSquared(Span<Vector3> src, Span<float> result)
    {
        var i = 0;
        var simdLength = src.Length - src.Length % batchSize;
        Span<float> x = stackalloc float[batchSize];
        Span<float> y = stackalloc float[batchSize];
        Span<float> z = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(src, i, x, y, z, batchSize);
            (new Vector<float>(x) * new Vector<float>(x)
                + new Vector<float>(y) * new Vector<float>(y)
                + new Vector<float>(z) * new Vector<float>(z)).CopyTo(result.Slice(i, batchSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = src[i].LengthSquared();
        }
    }

    public void Distance(Span<Vector3> left, Span<Vector3> right, Span<float> result)
    {
        DistanceSquared(left, right, result);

        SimdFloatRunner.ApplySqrt(result, left.Length);
    }

    public void DistanceSquared(Span<Vector3> left, Span<Vector3> right, Span<float> result)
    {
        var i = 0;
        var simdLength = left.Length - left.Length % batchSize;
        Span<float> lx = stackalloc float[batchSize];
        Span<float> ly = stackalloc float[batchSize];
        Span<float> lz = stackalloc float[batchSize];
        Span<float> rx = stackalloc float[batchSize];
        Span<float> ry = stackalloc float[batchSize];
        Span<float> rz = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(left, i, lx, ly, lz, batchSize);
            Gather(right, i, rx, ry, rz, batchSize);

            var dx = new Vector<float>(lx) - new Vector<float>(rx);
            var dy = new Vector<float>(ly) - new Vector<float>(ry);
            var dz = new Vector<float>(lz) - new Vector<float>(rz);
            (dx * dx + dy * dy + dz * dz).CopyTo(result.Slice(i, batchSize));
        }

        for (; i < left.Length; i++)
        {
            result[i] = Vector3.DistanceSquared(left[i], right[i]);
        }
    }

    public void FaceForward(Span<Vector3> src, Span<Vector3> normal, Span<float> incident, Span<Vector3> result) => serial3.FaceForward(src, normal, incident, result);

    public void FaceForward(Span<Vector3> src, Span<Vector3> normal, Span<Vector3> result) => serial3.FaceForward(src, normal, result);

    private static void Gather(ReadOnlySpan<Vector3> source, int start, Span<float> x, Span<float> y, Span<float> z, int count)
    {
        for (var lane = 0; lane < count; lane++)
        {
            var value = source[start + lane];
            x[lane] = value.X;
            y[lane] = value.Y;
            z[lane] = value.Z;
        }
    }

    private static Vector3 RefractScalar(Vector3 incident, Vector3 normal, float eta)
    {
        var dot = Vector3.Dot(normal, incident);
        var k = 1f - eta * eta * (1f - dot * dot);
        return k < 0f ? Vector3.Zero : eta * incident - (eta * dot + MathF.Sqrt(k)) * normal;
    }

    private static Vector3 MoveTowardsScalar(Vector3 current, Vector3 target, float maxDistanceDelta)
    {
        var toTarget = target - current;
        var distance = toTarget.Length();
        if (distance <= maxDistanceDelta || distance == 0f)
        {
            return target;
        }

        return current + toTarget / distance * maxDistanceDelta;
    }
}

internal sealed class SimdVector4Operation : ISpanVectorOperation<Vector4>
{
    private static readonly int floatVectorSize  = Vector<float>.Count;
    private static readonly int vector4BatchSize = Vector<float>.Count / 4;

    public bool Supported => SpanVectors.Accelerated;

    private static readonly SerialVector4Operation serial4 = new();

    public void Dot(Span<Vector4> left, Span<Vector4> right, Span<Vector4> result) => serial4.Dot(left, right, result);

    public void Cross(Span<Vector4> left, Span<Vector4> right, Span<Vector4> result) => serial4.Cross(left, right, result);

    public void Normalize(Span<Vector4> src, Span<Vector4> result) => serial4.Normalize(src, result);

    public void Angle(Span<Vector4> left, Span<Vector4> right, Span<float> result)
    {
        var leftValues = MemoryMarshal.Cast<Vector4, float>(left);
        var rightValues = MemoryMarshal.Cast<Vector4, float>(right);
        var i = 0;
        var simdLength = left.Length - left.Length % vector4BatchSize;
        Span<float> pairBuffer = stackalloc float[floatVectorSize];
        Span<float> dots = stackalloc float[vector4BatchSize];
        Span<float> leftLengths = stackalloc float[vector4BatchSize];
        Span<float> rightLengths = stackalloc float[vector4BatchSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            var vl = new Vector<float>(leftValues.Slice(offset, floatVectorSize));
            var vr = new Vector<float>(rightValues.Slice(offset, floatVectorSize));
            (vl * vr).CopyTo(pairBuffer);
            SimdPackedFloatRunner.SumGroups(pairBuffer, dots, 4, vector4BatchSize);
            (vl * vl).CopyTo(pairBuffer);
            SimdPackedFloatRunner.SumGroups(pairBuffer, leftLengths, 4, vector4BatchSize);
            (vr * vr).CopyTo(pairBuffer);
            SimdPackedFloatRunner.SumGroups(pairBuffer, rightLengths, 4, vector4BatchSize);

            for (var lane = 0; lane < vector4BatchSize; lane++)
            {
                var denominator = MathF.Sqrt(leftLengths[lane]) * MathF.Sqrt(rightLengths[lane]);
                result[i + lane] = denominator <= 0f
                    ? 0f
                    : MathF.Acos(Math.Clamp(dots[lane] / denominator, -1f, 1f));
            }
        }

        for (; i < left.Length; i++)
        {
            var l = left[i];
            var r = right[i];
            var denominator = l.Length() * r.Length();
            result[i] = denominator <= 0f ? 0f : MathF.Acos(Math.Clamp(Vector4.Dot(l, r) / denominator, -1f, 1f));
        }
    }

    public void Reflect(Span<Vector4> src, Span<Vector4> normal, Span<Vector4> result) => serial4.Reflect(src, normal, result);

    public void Refract(Span<Vector4> src, Span<Vector4> normal, Vector4 eta, Span<Vector4> result) => serial4.Refract(src, normal, eta, result);

    public void MoveTowards(Span<Vector4> src, Span<Vector4> target, Span<float> maxDistanceDelta, Span<Vector4> result) => serial4.MoveTowards(src, target, maxDistanceDelta, result);

    public void Length(Span<Vector4> src, Span<float> result)
    {
        LengthSquared(src, result);

        SimdFloatRunner.ApplySqrt(result, src.Length);
    }

    public void LengthSquared(Span<Vector4> src, Span<float> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector4, float>(src);
        var i = 0;
        var simdLength = src.Length - src.Length % vector4BatchSize;
        Span<float> squaredBuffer = stackalloc float[floatVectorSize];
        Span<float> lengths = stackalloc float[vector4BatchSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            var va = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            (va * va).CopyTo(squaredBuffer);
            SimdPackedFloatRunner.SumGroups(squaredBuffer, lengths, 4, vector4BatchSize);
            lengths.CopyTo(result.Slice(i, vector4BatchSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = src[i].LengthSquared();
        }
    }

    public void Distance(Span<Vector4> left, Span<Vector4> right, Span<float> result)
    {
        DistanceSquared(left, right, result);

        SimdFloatRunner.ApplySqrt(result, left.Length);
    }

    public void DistanceSquared(Span<Vector4> left, Span<Vector4> right, Span<float> result)
    {
        var leftValues = MemoryMarshal.Cast<Vector4, float>(left);
        var rightValues = MemoryMarshal.Cast<Vector4, float>(right);
        var i = 0;
        var simdLength = left.Length - left.Length % vector4BatchSize;
        Span<float> squaredBuffer = stackalloc float[floatVectorSize];
        Span<float> lengths = stackalloc float[vector4BatchSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            var vd = new Vector<float>(leftValues.Slice(offset, floatVectorSize)) - new Vector<float>(rightValues.Slice(offset, floatVectorSize));
            (vd * vd).CopyTo(squaredBuffer);
            SimdPackedFloatRunner.SumGroups(squaredBuffer, lengths, 4, vector4BatchSize);
            lengths.CopyTo(result.Slice(i, vector4BatchSize));
        }

        for (; i < left.Length; i++)
        {
            result[i] = Vector4.DistanceSquared(left[i], right[i]);
        }
    }

    public void FaceForward(Span<Vector4> src, Span<Vector4> normal, Span<float> incident, Span<Vector4> result) => serial4.FaceForward(src, normal, incident, result);

    public void FaceForward(Span<Vector4> src, Span<Vector4> normal, Span<Vector4> result) => serial4.FaceForward(src, normal, result);

    private static void WriteReplicatedScalars(ReadOnlySpan<float> source, Span<Vector4> destination, int startIndex, int count)
    {
        for (var lane = 0; lane < count; lane++)
        {
            var value = source[lane];
            destination[startIndex + lane] = new Vector4(value, value, value, value);
        }
    }

    private static Vector4 RefractScalar(Vector4 incident, Vector4 normal, float eta)
    {
        var dot = Vector4.Dot(normal, incident);
        var k = 1f - eta * eta * (1f - dot * dot);
        return k < 0f ? Vector4.Zero : eta * incident - (eta * dot + MathF.Sqrt(k)) * normal;
    }

    private static Vector4 MoveTowardsScalar(Vector4 current, Vector4 target, float maxDistanceDelta)
    {
        var toTarget = target - current;
        var distance = toTarget.Length();
        if (distance <= maxDistanceDelta || distance == 0f)
        {
            return target;
        }

        return current + toTarget / distance * maxDistanceDelta;
    }
}