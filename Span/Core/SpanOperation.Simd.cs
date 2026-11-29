using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Gubbins.Span;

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
    public bool Supported => Vector.IsHardwareAccelerated;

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
    private static void RunAdd(Span<T> src, T operand, Span<T> result)
    {
        var vb = new Vector<T>(operand);
        var i = 0;
        for (; i <= src.Length - vectorSize; i += vectorSize)
        {
            Store(Load(src, i) + vb, result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = Operations<T>.Add(src[i], operand);
        }
    }

    private static void RunSubtract(Span<T> src, T operand, Span<T> result)
    {
        var vb = new Vector<T>(operand);
        var i = 0;
        for (; i <= src.Length - vectorSize; i += vectorSize)
        {
            Store(Load(src, i) - vb, result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = Operations<T>.Subtract(src[i], operand);
        }
    }

    private static void RunMultiply(Span<T> src, T operand, Span<T> result)
    {
        var vb = new Vector<T>(operand);
        var i = 0;
        for (; i <= src.Length - vectorSize; i += vectorSize)
        {
            Store(Load(src, i) * vb, result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = Operations<T>.Multiply(src[i], operand);
        }
    }

    private static void RunDivide(Span<T> src, T operand, Span<T> result)
    {
        var vb = new Vector<T>(operand);
        var i = 0;
        for (; i <= src.Length - vectorSize; i += vectorSize)
        {
            Store(Load(src, i) / vb, result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = Operations<T>.Divide(src[i], operand);
        }
    }

    private static void RunModulo(Span<T> src, T operand, Span<T> result)
    {
        var vb = new Vector<T>(operand);
        var i = 0;
        for (; i <= src.Length - vectorSize; i += vectorSize)
        {
            Store(VectorMath.Modulo(Load(src, i), vb), result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = Operations<T>.Modulo(src[i], operand);
        }
    }

    private static void RunMax(Span<T> left, Span<T> right, Span<T> result)
    {
        if (left.Length != right.Length)
        {
            throw new ArgumentException("Left and right spans must have the same length.");
        }

        var i = 0;
        for (; i <= left.Length - vectorSize; i += vectorSize)
        {
            Store(Vector.Max(Load(left, i), Load(right, i)), result, i);
        }

        for (; i < left.Length; i++)
        {
            result[i] = Operations<T>.GreaterThan(left[i], right[i]) ? left[i] : right[i];
        }
    }

    private static void RunMin(Span<T> left, Span<T> right, Span<T> result)
    {
        if (left.Length != right.Length)
        {
            throw new ArgumentException("Left and right spans must have the same length.");
        }

        var i = 0;
        for (; i <= left.Length - vectorSize; i += vectorSize)
        {
            Store(Vector.Min(Load(left, i), Load(right, i)), result, i);
        }

        for (; i < left.Length; i++)
        {
            result[i] = Operations<T>.LessThan(left[i], right[i]) ? left[i] : right[i];
        }
    }

    /// <inheritdoc/>
    public void Add(Span<T> src, T operand, Span<T> result) => RunAdd(src, operand, result);

    /// <inheritdoc/>
    public void Subtract(Span<T> src, T operand, Span<T> result) => RunSubtract(src, operand, result);

    /// <inheritdoc/>
    public void Multiply(Span<T> src, T operand, Span<T> result) => RunMultiply(src, operand, result);

    /// <inheritdoc/>
    public void Divide(Span<T> src, T operand, Span<T> result) => RunDivide(src, operand, result);

    /// <inheritdoc/>
    public void Modulo(Span<T> src, T operand, Span<T> result) => RunModulo(src, operand, result);

    /// <inheritdoc />
    public void Max(Span<T> left, Span<T> right, Span<T> result) => RunMax(left, right, result);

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
    public void Min(Span<T> left, Span<T> right, Span<T> result) => RunMin(left, right, result);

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
        => RunMasked(src, operand, result, mask, NumberOperation.Add);

    /// <inheritdoc />
    public void SubtractMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => RunMasked(src, operand, result, mask, NumberOperation.Subtract);

    /// <inheritdoc />
    public void MultiplyMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => RunMasked(src, operand, result, mask, NumberOperation.Multiply);

    /// <inheritdoc />
    public void DivideMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => RunMasked(src, operand, result, mask, NumberOperation.Divide);

    /// <inheritdoc />
    public void ModuloMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => RunMasked(src, operand, result, mask, NumberOperation.Modulo);

    /// <inheritdoc />
    public void MaxMasked(Span<T> left, Span<T> right, Span<T> result, ReadOnlySpan<bool> mask)
    {
        Operations<T>.ValidateMaskedPair(left, right, result, mask);
        RunMaskedPair(left, right, result, mask, static (l, r) => Operations<T>.GreaterThan(l, r) ? l : r);
    }

    /// <inheritdoc />
    public void MinMasked(Span<T> left, Span<T> right, Span<T> result, ReadOnlySpan<bool> mask)
    {
        Operations<T>.ValidateMaskedPair(left, right, result, mask);
        RunMaskedPair(left, right, result, mask, static (l, r) => Operations<T>.LessThan(l, r) ? l : r);
    }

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
    private static void RunMasked(
        Span<T> src,
        T operand,
        Span<T> result,
        ReadOnlySpan<bool> mask,
        NumberOperation operation)
    {
        Operations<T>.ValidateMaskedOperand(src, result, mask);

        var vectorOperand = new Vector<T>(operand);
        var i = 0;
        var vectorEnd = src.Length - src.Length % vectorSize;
        for (; i < vectorEnd; i += vectorSize)
        {
            var computed = Apply(Load(src, i), vectorOperand, operation);
            StoreMasked(computed, result, mask, i);
        }

        for (; i < src.Length; i++)
        {
            if (mask[i])
            {
                result[i] = ApplyScalar(src[i], operand, operation);
            }
        }
    }

    private static void RunMaskedPair(
        Span<T> left,
        Span<T> right,
        Span<T> result,
        ReadOnlySpan<bool> mask,
        Func<T, T, T> operation)
    {
        for (var i = 0; i < left.Length; i++)
        {
            if (mask[i])
            {
                result[i] = operation(left[i], right[i]);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Vector<T> Apply(Vector<T> value, Vector<T> operand, NumberOperation operation)
        => operation switch
        {
            NumberOperation.Add      => value + operand,
            NumberOperation.Subtract => value - operand,
            NumberOperation.Multiply => value * operand,
            NumberOperation.Divide   => value / operand,
            NumberOperation.Modulo   => VectorMath.Modulo(value, operand),
            _                             => value
        };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static T ApplyScalar(T value, T operand, NumberOperation operation)
        => operation switch
        {
            NumberOperation.Add      => Operations<T>.Add(value, operand),
            NumberOperation.Subtract => Operations<T>.Subtract(value, operand),
            NumberOperation.Multiply => Operations<T>.Multiply(value, operand),
            NumberOperation.Divide   => Operations<T>.Divide(value, operand),
            NumberOperation.Modulo   => Operations<T>.Modulo(value, operand),
            _                             => value
        };

    private static void StoreMasked(Vector<T> computed, Span<T> result, ReadOnlySpan<bool> mask, int offset)
    {
#if NET10_0_OR_GREATER
        // Blend with whatever the caller already stored, so false lanes stay untouched (and in-place use keeps
        // the original element). ConditionalSelect reads the sign bit of each lane, hence TrueLane.
        var condition = LoadMask(mask, offset);
        var blended = Vector.ConditionalSelect(condition, computed, Load(result, offset));
        Store(blended, result, offset);
#else
        Span<T> buffer = stackalloc T[vectorSize];
        computed.CopyTo(buffer);
        for (var i = 0; i < vectorSize; i++)
        {
            if (mask[offset + i])
            {
                result[offset + i] = buffer[i];
            }
        }
#endif
    }

#if NET10_0_OR_GREATER
    private static Vector<T> LoadMask(ReadOnlySpan<bool> mask, int offset)
    {
        Span<T> buffer = stackalloc T[Vector<T>.Count];
        for (var i = 0; i < vectorSize; i++)
        {
            buffer[i] = mask[offset + i] ? TrueLane : default;
        }

        return new Vector<T>(buffer);
    }
#endif
}

#if NET7_0_OR_GREATER
internal static class SimdShiftRunner<T> where T : unmanaged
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

    public static void Run<TOp>(Span<T> src, int count, Span<T> result, ScalarShiftOp scalarOp)
        where TOp : struct, IShiftOp
    {
        var op = default(TOp);
        var i = 0;
        var length = src.Length - vectorSize;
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
        ScalarShiftOp scalarOp)
        where TOp : struct, IShiftOp
    {
        Operations<T>.ValidateMaskedOperand(src, result, mask);

        var op = default(TOp);
        Span<T> buffer = stackalloc T[vectorSize];
        var i = 0;
        var length = src.Length - vectorSize;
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
/// Vector shift kernels for <see cref="SimdShiftRunner{T}"/>.
/// </summary>
internal static class SimdShiftOps
{
    public readonly struct IntShiftLeft : SimdShiftRunner<int>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<int> Apply(Vector<int> value, int count) => Vector.ShiftLeft(value, count);
    }

    public readonly struct IntShiftRightArithmetic : SimdShiftRunner<int>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<int> Apply(Vector<int> value, int count) => Vector.ShiftRightArithmetic(value, count);
    }

    public readonly struct LongShiftLeft : SimdShiftRunner<long>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<long> Apply(Vector<long> value, int count) => Vector.ShiftLeft(value, count);
    }

    public readonly struct LongShiftRightArithmetic : SimdShiftRunner<long>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<long> Apply(Vector<long> value, int count) => Vector.ShiftRightArithmetic(value, count);
    }

    public readonly struct UintShiftLeft : SimdShiftRunner<uint>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<uint> Apply(Vector<uint> value, int count) => Vector.ShiftLeft(value, count);
    }

    public readonly struct UintShiftRightLogical : SimdShiftRunner<uint>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<uint> Apply(Vector<uint> value, int count) => Vector.ShiftRightLogical(value, count);
    }

    public readonly struct UlongShiftLeft : SimdShiftRunner<ulong>.IShiftOp
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<ulong> Apply(Vector<ulong> value, int count) => Vector.ShiftLeft(value, count);
    }

    public readonly struct UlongShiftRightLogical : SimdShiftRunner<ulong>.IShiftOp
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
    public bool Supported => Vector.IsHardwareAccelerated;

    public void ShiftLeft(Span<int> src, int count, Span<int> result) =>
        SimdShiftRunner<int>.Run<SimdShiftOps.IntShiftLeft>(src, count, result, static (v, c) => v << c);

    public void ShiftRight(Span<int> src, int count, Span<int> result) =>
        SimdShiftRunner<int>.Run<SimdShiftOps.IntShiftRightArithmetic>(src, count, result, static (v, c) => v >> c);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask) =>
        SimdShiftRunner<int>.RunMasked<SimdShiftOps.IntShiftLeft>(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask) =>
        SimdShiftRunner<int>.RunMasked<SimdShiftOps.IntShiftRightArithmetic>(src, count, result, mask, static (v, c) => v >> c);
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdLongOperation : ISpanShift<long>
{
    /// <inheritdoc/>
    public bool Supported => Vector.IsHardwareAccelerated;

    public void ShiftLeft(Span<long> src, int count, Span<long> result) =>
        SimdShiftRunner<long>.Run<SimdShiftOps.LongShiftLeft>(src, count, result, static (v, c) => v << c);

    public void ShiftRight(Span<long> src, int count, Span<long> result) =>
        SimdShiftRunner<long>.Run<SimdShiftOps.LongShiftRightArithmetic>(src, count, result, static (v, c) => v >> c);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask) =>
        SimdShiftRunner<long>.RunMasked<SimdShiftOps.LongShiftLeft>(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask) =>
        SimdShiftRunner<long>.RunMasked<SimdShiftOps.LongShiftRightArithmetic>(src, count, result, mask, static (v, c) => v >> c);
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdUintOperation : ISpanShift<uint>
{
    /// <inheritdoc/>
    public bool Supported => Vector.IsHardwareAccelerated;

    public void ShiftLeft(Span<uint> src, int count, Span<uint> result) =>
        SimdShiftRunner<uint>.Run<SimdShiftOps.UintShiftLeft>(src, count, result, static (v, c) => v << c);

    public void ShiftRight(Span<uint> src, int count, Span<uint> result) =>
        SimdShiftRunner<uint>.Run<SimdShiftOps.UintShiftRightLogical>(src, count, result, static (v, c) => v >> c);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask) =>
        SimdShiftRunner<uint>.RunMasked<SimdShiftOps.UintShiftLeft>(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask) =>
        SimdShiftRunner<uint>.RunMasked<SimdShiftOps.UintShiftRightLogical>(src, count, result, mask, static (v, c) => v >> c);
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdUlongOperation : ISpanShift<ulong>
{
    /// <inheritdoc/>
    public bool Supported => Vector.IsHardwareAccelerated;

    public void ShiftLeft(Span<ulong> src, int count, Span<ulong> result) =>
        SimdShiftRunner<ulong>.Run<SimdShiftOps.UlongShiftLeft>(src, count, result, static (v, c) => v << c);

    public void ShiftRight(Span<ulong> src, int count, Span<ulong> result) =>
        SimdShiftRunner<ulong>.Run<SimdShiftOps.UlongShiftRightLogical>(src, count, result, static (v, c) => v >> c);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask) =>
        SimdShiftRunner<ulong>.RunMasked<SimdShiftOps.UlongShiftLeft>(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask) =>
        SimdShiftRunner<ulong>.RunMasked<SimdShiftOps.UlongShiftRightLogical>(src, count, result, mask, static (v, c) => v >> c);
}
#endif

internal static class SimdRealRunner<T> where T : unmanaged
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

    public static void RunUnary<TOp>(Span<T> src, Span<T> result, UnaryScalarOp scalarOp)
        where TOp : struct, IUnaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = src.Length - vectorSize;
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(src, i)), result, i);
        }

        for (; i < src.Length; i++)
        {
            result[i] = scalarOp(src[i]);
        }
    }

    public static void RunBinary<TOp>(Span<T> left, Span<T> right, Span<T> result, BinaryScalarOp scalarOp)
        where TOp : struct, IBinaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = left.Length - vectorSize;
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(left, i), SimdVector<T>.Load(right, i)), result, i);
        }

        for (; i < left.Length; i++)
        {
            result[i] = scalarOp(left[i], right[i]);
        }
    }

    public static void RunBinaryRightScalar<TOp>(Span<T> left, T right, Span<T> result, BinaryScalarOp scalarOp)
        where TOp : struct, IBinaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = left.Length - vectorSize;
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

    public static void RunTernary<TOp>(Span<T> a, Span<T> b, Span<T> c, Span<T> result, TernaryScalarOp scalarOp)
        where TOp : struct, ITernaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = a.Length - vectorSize;
        for (; i <= length; i += vectorSize)
        {
            SimdVector<T>.Store(op.Apply(SimdVector<T>.Load(a, i), SimdVector<T>.Load(b, i), SimdVector<T>.Load(c, i)), result, i);
        }

        for (; i < a.Length; i++)
        {
            result[i] = scalarOp(a[i], b[i], c[i]);
        }
    }

    public static void RunTernaryMiddleScalar<TOp>(Span<T> a, T b, Span<T> c, Span<T> result, TernaryScalarOp scalarOp)
        where TOp : struct, ITernaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = a.Length - vectorSize;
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

    public static void RunUnaryWithTwoScalars<TOp>(Span<T> src, T b, T c, Span<T> result, TernaryScalarOp scalarOp)
        where TOp : struct, ITernaryOp
    {
        var op = default(TOp);
        var i = 0;
        var length = src.Length - vectorSize;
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
/// Vector kernels for <see cref="SimdRealRunner{T}"/> over <c>float</c>.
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
    public readonly struct Sqrt : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => Vector.SquareRoot(value);
    }

    /// <summary>
    /// Round towards positive infinity.
    /// </summary>
    public readonly struct Ceiling : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Ceiling(value);
    }

    /// <summary>
    /// Round towards negative infinity.
    /// </summary>
    public readonly struct Floor : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Floor(value);
    }

    /// <summary>
    /// Round to the nearest integer.
    /// </summary>
    public readonly struct Round : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Round(value);
    }

    /// <summary>
    /// Round towards zero.
    /// </summary>
    public readonly struct Truncate : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Truncate(value);
    }

    /// <summary>
    /// Exponential.
    /// </summary>
    public readonly struct Exp : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Exp(value);
    }

    /// <summary>
    /// Natural logarithm.
    /// </summary>
    public readonly struct Log : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Log(value);
    }

    /// <summary>
    /// Sine.
    /// </summary>
    public readonly struct Sin : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Sin(value);
    }

    /// <summary>
    /// Cosine.
    /// </summary>
    public readonly struct Cos : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Cos(value);
    }

    /// <summary>
    /// Tangent.
    /// </summary>
    public readonly struct Tan : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Tan(value);
    }

    /// <summary>
    /// Hyperbolic sine.
    /// </summary>
    public readonly struct Sinh : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Sinh(value);
    }

    /// <summary>
    /// Hyperbolic cosine.
    /// </summary>
    public readonly struct Cosh : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Cosh(value);
    }

    /// <summary>
    /// Hyperbolic tangent.
    /// </summary>
    public readonly struct Tanh : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Tanh(value);
    }

    /// <summary>
    /// Inverse sine.
    /// </summary>
    public readonly struct Asin : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Asin(value);
    }

    /// <summary>
    /// Inverse cosine.
    /// </summary>
    public readonly struct Acos : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Acos(value);
    }

    /// <summary>
    /// Inverse tangent.
    /// </summary>
    public readonly struct Atan : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Atan(value);
    }

    /// <summary>
    /// Inverse hyperbolic sine.
    /// </summary>
    public readonly struct Asinh : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Asinh(value);
    }

    /// <summary>
    /// Inverse hyperbolic cosine.
    /// </summary>
    public readonly struct Acosh : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Acosh(value);
    }

    /// <summary>
    /// Inverse hyperbolic tangent.
    /// </summary>
    public readonly struct Atanh : SimdRealRunner<float>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> value) => VectorMath.Atanh(value);
    }

    /// <summary>
    /// Hypotenuse.
    /// </summary>
    public readonly struct Hypot : SimdRealRunner<float>.IBinaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> left, Vector<float> right) => VectorMath.Hypot(left, right);
    }

    /// <summary>
    /// Power.
    /// </summary>
    public readonly struct Pow : SimdRealRunner<float>.IBinaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> left, Vector<float> right) => VectorMath.Pow(left, right);
    }

    /// <summary>
    /// Clamp between the second and third operands.
    /// </summary>
    public readonly struct Clamp : SimdRealRunner<float>.ITernaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> a, Vector<float> b, Vector<float> c) => VectorMath.Clamp(a, b, c);
    }

    /// <summary>
    /// Linear interpolation.
    /// </summary>
    public readonly struct Lerp : SimdRealRunner<float>.ITernaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<float> Apply(Vector<float> a, Vector<float> b, Vector<float> c) => VectorMath.Lerp(a, b, c);
    }
}

/// <summary>
/// Vector kernels for <see cref="SimdRealRunner{T}"/> over <c>double</c>.
/// </summary>
/// <remarks>
/// See <see cref="SimdFloatOps"/> for why these are structs selected through a type parameter.
/// </remarks>
internal static class SimdDoubleOps
{
    /// <summary>
    /// Square root.
    /// </summary>
    public readonly struct Sqrt : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => Vector.SquareRoot(value);
    }

    /// <summary>
    /// Round towards positive infinity.
    /// </summary>
    public readonly struct Ceiling : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Ceiling(value);
    }

    /// <summary>
    /// Round towards negative infinity.
    /// </summary>
    public readonly struct Floor : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Floor(value);
    }

    /// <summary>
    /// Round to the nearest integer.
    /// </summary>
    public readonly struct Round : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Round(value);
    }

    /// <summary>
    /// Round towards zero.
    /// </summary>
    public readonly struct Truncate : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Truncate(value);
    }

    /// <summary>
    /// Exponential.
    /// </summary>
    public readonly struct Exp : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Exp(value);
    }

    /// <summary>
    /// Natural logarithm.
    /// </summary>
    public readonly struct Log : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Log(value);
    }

    /// <summary>
    /// Sine.
    /// </summary>
    public readonly struct Sin : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Sin(value);
    }

    /// <summary>
    /// Cosine.
    /// </summary>
    public readonly struct Cos : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Cos(value);
    }

    /// <summary>
    /// Tangent.
    /// </summary>
    public readonly struct Tan : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Tan(value);
    }

    /// <summary>
    /// Hyperbolic sine.
    /// </summary>
    public readonly struct Sinh : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Sinh(value);
    }

    /// <summary>
    /// Hyperbolic cosine.
    /// </summary>
    public readonly struct Cosh : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Cosh(value);
    }

    /// <summary>
    /// Hyperbolic tangent.
    /// </summary>
    public readonly struct Tanh : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Tanh(value);
    }

    /// <summary>
    /// Inverse sine.
    /// </summary>
    public readonly struct Asin : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Asin(value);
    }

    /// <summary>
    /// Inverse cosine.
    /// </summary>
    public readonly struct Acos : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Acos(value);
    }

    /// <summary>
    /// Inverse tangent.
    /// </summary>
    public readonly struct Atan : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Atan(value);
    }

    /// <summary>
    /// Inverse hyperbolic sine.
    /// </summary>
    public readonly struct Asinh : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Asinh(value);
    }

    /// <summary>
    /// Inverse hyperbolic cosine.
    /// </summary>
    public readonly struct Acosh : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Acosh(value);
    }

    /// <summary>
    /// Inverse hyperbolic tangent.
    /// </summary>
    public readonly struct Atanh : SimdRealRunner<double>.IUnaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> value) => VectorMath.Atanh(value);
    }

    /// <summary>
    /// Hypotenuse.
    /// </summary>
    public readonly struct Hypot : SimdRealRunner<double>.IBinaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> left, Vector<double> right) => VectorMath.Hypot(left, right);
    }

    /// <summary>
    /// Power.
    /// </summary>
    public readonly struct Pow : SimdRealRunner<double>.IBinaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> left, Vector<double> right) => VectorMath.Pow(left, right);
    }

    /// <summary>
    /// Clamp between the second and third operands.
    /// </summary>
    public readonly struct Clamp : SimdRealRunner<double>.ITernaryOp
    {
        /// <inheritdoc/>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Vector<double> Apply(Vector<double> a, Vector<double> b, Vector<double> c) => VectorMath.Clamp(a, b, c);
    }

    /// <summary>
    /// Linear interpolation.
    /// </summary>
    public readonly struct Lerp : SimdRealRunner<double>.ITernaryOp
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
    public bool Supported => Vector.IsHardwareAccelerated;

    public void Sqrt(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Sqrt>(src, result, MathF.Sqrt);

    public void Ceiling(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Ceiling>(src, result, MathF.Ceiling);

    public void Floor(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Floor>(src, result, MathF.Floor);

    public void Clamp(Span<float> src, Span<float> min, Span<float> max, Span<float> result) =>
        SimdRealRunner<float>.RunTernary<SimdFloatOps.Clamp>(src, min, max, result, static (v, mn, mx) => MathF.Min(MathF.Max(v, mn), mx));

    public void Clamp(Span<float> src, float min, float max, Span<float> result) =>
        SimdRealRunner<float>.RunUnaryWithTwoScalars<SimdFloatOps.Clamp>(src, min, max, result, static (v, mn, mx) => MathF.Min(MathF.Max(v, mn), mx));

    public void Lerp(Span<float> x, Span<float> y, Span<float> amount, Span<float> result) =>
        SimdRealRunner<float>.RunTernary<SimdFloatOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t);

    public void Lerp(Span<float> x, float y, Span<float> amount, Span<float> result) =>
        SimdRealRunner<float>.RunTernaryMiddleScalar<SimdFloatOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t);

    public void Hypot(Span<float> x, Span<float> y, Span<float> result) =>
        SimdRealRunner<float>.RunBinary<SimdFloatOps.Hypot>(x, y, result, static (a, b) => MathF.Sqrt(a * a + b * b));

    public void Hypot(Span<float> x, float y, Span<float> result) =>
        SimdRealRunner<float>.RunBinaryRightScalar<SimdFloatOps.Hypot>(x, y, result, static (a, b) => MathF.Sqrt(a * a + b * b));

    public void Pow(Span<float> src, float exponent, Span<float> result) =>
        SimdRealRunner<float>.RunBinaryRightScalar<SimdFloatOps.Pow>(src, exponent, result, MathF.Pow);

    public void Pow(Span<float> src, Span<float> exponent, Span<float> result) =>
        SimdRealRunner<float>.RunBinary<SimdFloatOps.Pow>(src, exponent, result, MathF.Pow);

    public void Round(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Round>(src, result, MathF.Round);

    public void Exp(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Exp>(src, result, MathF.Exp);

    public void Log(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Log>(src, result, MathF.Log);

    public void Truncate(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Truncate>(src, result, MathF.Truncate);

    public void Sin(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Sin>(src, result, MathF.Sin);

    public void Cos(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Cos>(src, result, MathF.Cos);

    public void Tan(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Tan>(src, result, MathF.Tan);

    public void Sinh(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Sinh>(src, result, MathF.Sinh);

    public void Cosh(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Cosh>(src, result, MathF.Cosh);

    public void Tanh(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Tanh>(src, result, MathF.Tanh);

    public void Asin(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Asin>(src, result, MathF.Asin);

    public void Acos(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Acos>(src, result, MathF.Acos);

    public void Atan(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Atan>(src, result, MathF.Atan);

    public void Asinh(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Asinh>(src, result, MathF.Asinh);

    public void Acosh(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Acosh>(src, result, MathF.Acosh);

    public void Atanh(Span<float> src, Span<float> result) =>
        SimdRealRunner<float>.RunUnary<SimdFloatOps.Atanh>(src, result, MathF.Atanh);
}

/// <summary>
/// SIMD span operation.
/// </summary>
internal sealed class SimdDoubleOperation : ISpanRealOperation<double>
{
    public bool Supported => Vector.IsHardwareAccelerated;

    public void Sqrt(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Sqrt>(src, result, Math.Sqrt);

    public void Ceiling(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Ceiling>(src, result, Math.Ceiling);

    public void Floor(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Floor>(src, result, Math.Floor);

    public void Clamp(Span<double> src, Span<double> min, Span<double> max, Span<double> result) =>
        SimdRealRunner<double>.RunTernary<SimdDoubleOps.Clamp>(src, min, max, result, Math.Clamp);

    public void Clamp(Span<double> src, double min, double max, Span<double> result) =>
        SimdRealRunner<double>.RunUnaryWithTwoScalars<SimdDoubleOps.Clamp>(src, min, max, result, Math.Clamp);

    public void Lerp(Span<double> x, Span<double> y, Span<double> amount, Span<double> result) =>
        SimdRealRunner<double>.RunTernary<SimdDoubleOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t);

    public void Lerp(Span<double> x, double y, Span<double> amount, Span<double> result) =>
        SimdRealRunner<double>.RunTernaryMiddleScalar<SimdDoubleOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t);

    public void Hypot(Span<double> x, Span<double> y, Span<double> result) =>
        SimdRealRunner<double>.RunBinary<SimdDoubleOps.Hypot>(x, y, result, static (a, b) => Math.Sqrt(a * a + b * b));

    public void Hypot(Span<double> x, double y, Span<double> result) =>
        SimdRealRunner<double>.RunBinaryRightScalar<SimdDoubleOps.Hypot>(x, y, result, static (a, b) => Math.Sqrt(a * a + b * b));

    public void Pow(Span<double> src, double exponent, Span<double> result) =>
        SimdRealRunner<double>.RunBinaryRightScalar<SimdDoubleOps.Pow>(src, exponent, result, Math.Pow);

    public void Pow(Span<double> src, Span<double> exponent, Span<double> result) =>
        SimdRealRunner<double>.RunBinary<SimdDoubleOps.Pow>(src, exponent, result, Math.Pow);

    public void Round(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Round>(src, result, Math.Round);

    public void Exp(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Exp>(src, result, Math.Exp);

    public void Log(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Log>(src, result, Math.Log);

    public void Truncate(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Truncate>(src, result, Math.Truncate);

    public void Sin(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Sin>(src, result, Math.Sin);

    public void Cos(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Cos>(src, result, Math.Cos);

    public void Tan(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Tan>(src, result, Math.Tan);

    public void Sinh(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Sinh>(src, result, Math.Sinh);

    public void Cosh(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Cosh>(src, result, Math.Cosh);

    public void Tanh(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Tanh>(src, result, Math.Tanh);

    public void Asin(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Asin>(src, result, Math.Asin);

    public void Acos(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Acos>(src, result, Math.Acos);

    public void Atan(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Atan>(src, result, Math.Atan);

    public void Asinh(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Asinh>(src, result, Math.Asinh);

    public void Acosh(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Acosh>(src, result, Math.Acosh);

    public void Atanh(Span<double> src, Span<double> result) =>
        SimdRealRunner<double>.RunUnary<SimdDoubleOps.Atanh>(src, result, Math.Atanh);
}

internal sealed class SimdVector2Operation : ISpanVectorOperation<Vector2>
{
    private static readonly int floatVectorSize  = Vector<float>.Count;
    private static readonly int vector2BatchSize = Vector<float>.Count / 2;

    public bool Supported => Vector.IsHardwareAccelerated;

    public void Dot(Span<Vector2> left, Span<Vector2> right, Span<Vector2> result)
    {
        var leftValues = MemoryMarshal.Cast<Vector2, float>(left);
        var rightValues = MemoryMarshal.Cast<Vector2, float>(right);
        var i = 0;
        var simdLength = left.Length - left.Length % vector2BatchSize;
        Span<float> productBuffer = stackalloc float[floatVectorSize];
        Span<float> dotPairs = stackalloc float[vector2BatchSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var va = new Vector<float>(leftValues.Slice(offset, floatVectorSize));
            var vb = new Vector<float>(rightValues.Slice(offset, floatVectorSize));
            (va * vb).CopyTo(productBuffer);
            SimdPackedFloatRunner.SumGroups(productBuffer, dotPairs, 2, vector2BatchSize);
            WriteReplicatedScalars(dotPairs, result, i, vector2BatchSize);
        }

        for (; i < left.Length; i++)
        {
            var dot = Vector2.Dot(left[i], right[i]);
            result[i] = new Vector2(dot, dot);
        }
    }

    public void Cross(Span<Vector2> left, Span<Vector2> right, Span<Vector2> result)
    {
        var leftValues = MemoryMarshal.Cast<Vector2, float>(left);
        var rightValues = MemoryMarshal.Cast<Vector2, float>(right);
        var resultValues = MemoryMarshal.Cast<Vector2, float>(result);
        var i = 0;
        var simdLength = left.Length - left.Length % vector2BatchSize;
        Span<float> leftBuffer = stackalloc float[floatVectorSize];
        Span<float> rightBuffer = stackalloc float[floatVectorSize];
        Span<float> crossPairs = stackalloc float[vector2BatchSize];
        Span<float> crossExpanded = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            new Vector<float>(leftValues.Slice(offset, floatVectorSize)).CopyTo(leftBuffer);
            new Vector<float>(rightValues.Slice(offset, floatVectorSize)).CopyTo(rightBuffer);

            for (var pair = 0; pair < vector2BatchSize; pair++)
            {
                var lane = pair * 2;
                crossPairs[pair] = leftBuffer[lane] * rightBuffer[lane + 1] - leftBuffer[lane + 1] * rightBuffer[lane];
            }

            SimdPackedFloatRunner.ExpandGroups(crossPairs, crossExpanded, 2, vector2BatchSize);
            new Vector<float>(crossExpanded).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < left.Length; i++)
        {
            var l = left[i];
            var r = right[i];
            var cross = l.X * r.Y - l.Y * r.X;
            result[i] = new Vector2(cross, cross);
        }
    }

    public void Normalize(Span<Vector2> src, Span<Vector2> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector2, float>(src);
        var resultValues = MemoryMarshal.Cast<Vector2, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector2BatchSize;
        Span<float> squaredBuffer = stackalloc float[floatVectorSize];
        Span<float> lengths = stackalloc float[vector2BatchSize];
        Span<float> expandedLengths = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var va = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            (va * va).CopyTo(squaredBuffer);
            SimdPackedFloatRunner.SumGroups(squaredBuffer, lengths, 2, vector2BatchSize);

            for (var pair = 0; pair < vector2BatchSize; pair++)
            {
                lengths[pair] = MathF.Sqrt(lengths[pair]);
            }

            SimdPackedFloatRunner.ExpandGroups(lengths, expandedLengths, 2, vector2BatchSize);
            (va / new Vector<float>(expandedLengths)).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = Vector2.Normalize(src[i]);
        }
    }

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

    public void Reflect(Span<Vector2> src, Span<Vector2> normal, Span<Vector2> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector2, float>(src);
        var normalValues = MemoryMarshal.Cast<Vector2, float>(normal);
        var resultValues = MemoryMarshal.Cast<Vector2, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector2BatchSize;
        Span<float> productBuffer = stackalloc float[floatVectorSize];
        Span<float> dotPairs = stackalloc float[vector2BatchSize];
        Span<float> expandedDots = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var vn = new Vector<float>(normalValues.Slice(offset, floatVectorSize));
            (vs * vn).CopyTo(productBuffer);
            SimdPackedFloatRunner.SumGroups(productBuffer, dotPairs, 2, vector2BatchSize);
            SimdPackedFloatRunner.ExpandGroups(dotPairs, expandedDots, 2, vector2BatchSize);
            (vs - vn * (new Vector<float>(expandedDots) + new Vector<float>(expandedDots))).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = Vector2.Reflect(src[i], normal[i]);
        }
    }

    public void Refract(Span<Vector2> src, Span<Vector2> normal, Vector2 eta, Span<Vector2> result)
    {
        // Use eta.X as scalar ratio because Vector2 refraction is scalar-based.
        var etaRatio = eta.X;
        var srcValues = MemoryMarshal.Cast<Vector2, float>(src);
        var normalValues = MemoryMarshal.Cast<Vector2, float>(normal);
        var resultValues = MemoryMarshal.Cast<Vector2, float>(result);
        var etaVector = new Vector<float>(etaRatio);
        var i = 0;
        var simdLength = src.Length - src.Length % vector2BatchSize;
        Span<float> productBuffer = stackalloc float[floatVectorSize];
        Span<float> dotPairs = stackalloc float[vector2BatchSize];
        Span<float> kPairs = stackalloc float[vector2BatchSize];
        Span<float> factorPairs = stackalloc float[vector2BatchSize];
        Span<float> expandedK = stackalloc float[floatVectorSize];
        Span<float> expandedFactors = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var vn = new Vector<float>(normalValues.Slice(offset, floatVectorSize));
            (vs * vn).CopyTo(productBuffer);
            SimdPackedFloatRunner.SumGroups(productBuffer, dotPairs, 2, vector2BatchSize);

            for (var pair = 0; pair < vector2BatchSize; pair++)
            {
                var dot = dotPairs[pair];
                var k = 1f - etaRatio * etaRatio * (1f - dot * dot);
                kPairs[pair]      = k;
                factorPairs[pair] = etaRatio * dot + (k < 0f ? 0f : MathF.Sqrt(k));
            }

            SimdPackedFloatRunner.ExpandGroups(kPairs, expandedK, 2, vector2BatchSize);
            SimdPackedFloatRunner.ExpandGroups(factorPairs, expandedFactors, 2, vector2BatchSize);

            var refracted = etaVector * vs - vn * new Vector<float>(expandedFactors);
            var zeroMask = Vector.LessThan(new Vector<float>(expandedK), Vector<float>.Zero);
            Vector.ConditionalSelect(zeroMask, Vector<float>.Zero, refracted).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            var incident = src[i];
            var n = normal[i];
            var dot = Vector2.Dot(n, incident);
            var k = 1f - etaRatio * etaRatio * (1f - dot * dot);
            result[i] = k < 0f
                ? Vector2.Zero
                : etaRatio * incident - (etaRatio * dot + MathF.Sqrt(k)) * n;
        }
    }

    public void MoveTowards(Span<Vector2> src, Span<Vector2> target, Span<float> maxDistanceDelta, Span<Vector2> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector2, float>(src);
        var targetValues = MemoryMarshal.Cast<Vector2, float>(target);
        var resultValues = MemoryMarshal.Cast<Vector2, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector2BatchSize;
        Span<float> squaredBuffer = stackalloc float[floatVectorSize];
        Span<float> distances = stackalloc float[vector2BatchSize];
        Span<float> expandedDistances = stackalloc float[floatVectorSize];
        Span<float> expandedMaxDelta = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var vt = new Vector<float>(targetValues.Slice(offset, floatVectorSize));
            var vd = vt - vs;
            (vd * vd).CopyTo(squaredBuffer);
            SimdPackedFloatRunner.SumGroups(squaredBuffer, distances, 2, vector2BatchSize);

            for (var pair = 0; pair < vector2BatchSize; pair++)
            {
                distances[pair] = MathF.Sqrt(distances[pair]);
            }

            SimdPackedFloatRunner.ExpandGroups(distances, expandedDistances, 2, vector2BatchSize);
            SimdPackedFloatRunner.ExpandGroups(maxDistanceDelta.Slice(i, vector2BatchSize), expandedMaxDelta, 2, vector2BatchSize);

            var vDistance = new Vector<float>(expandedDistances);
            var vMaxDelta = new Vector<float>(expandedMaxDelta);
            var moved = vs + vd / vDistance * vMaxDelta;
            var useTargetMask = Vector.LessThanOrEqual(vDistance, vMaxDelta) | Vector.Equals(vDistance, Vector<float>.Zero);
            Vector.ConditionalSelect(useTargetMask, vt, moved).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            var current = src[i];
            var toTarget = target[i] - current;
            var distance = toTarget.Length();
            var maxDelta = maxDistanceDelta[i];

            if (distance <= maxDelta || distance == 0f)
            {
                result[i] = target[i];
                continue;
            }

            result[i] = current + toTarget / distance * maxDelta;
        }
    }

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

    public void FaceForward(Span<Vector2> src, Span<Vector2> normal, Span<float> incident, Span<Vector2> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector2, float>(src);
        var resultValues = MemoryMarshal.Cast<Vector2, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector2BatchSize;
        Span<float> expandedIncident = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            SimdPackedFloatRunner.ExpandGroups(incident.Slice(i, vector2BatchSize), expandedIncident, 2, vector2BatchSize);
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var mask = Vector.LessThan(new Vector<float>(expandedIncident), Vector<float>.Zero);
            Vector.ConditionalSelect(mask, vs, -vs).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = incident[i] < 0f ? src[i] : -src[i];
        }
    }

    public void FaceForward(Span<Vector2> src, Span<Vector2> normal, Span<Vector2> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector2, float>(src);
        var normalValues = MemoryMarshal.Cast<Vector2, float>(normal);
        var resultValues = MemoryMarshal.Cast<Vector2, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector2BatchSize;
        Span<float> productBuffer = stackalloc float[floatVectorSize];
        Span<float> dotPairs = stackalloc float[vector2BatchSize];
        Span<float> expandedDots = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector2BatchSize)
        {
            var offset = i * 2;
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var vn = new Vector<float>(normalValues.Slice(offset, floatVectorSize));
            (vs * vn).CopyTo(productBuffer);
            SimdPackedFloatRunner.SumGroups(productBuffer, dotPairs, 2, vector2BatchSize);
            SimdPackedFloatRunner.ExpandGroups(dotPairs, expandedDots, 2, vector2BatchSize);
            var mask = Vector.LessThan(new Vector<float>(expandedDots), Vector<float>.Zero);
            Vector.ConditionalSelect(mask, vs, -vs).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = Vector2.Dot(normal[i], src[i]) < 0f ? src[i] : -src[i];
        }
    }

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

    public bool Supported => Vector.IsHardwareAccelerated;

    public void Dot(Span<Vector3> left, Span<Vector3> right, Span<Vector3> result)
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

        for (; i < simdLength; i += batchSize)
        {
            Gather(left, i, lx, ly, lz, batchSize);
            Gather(right, i, rx, ry, rz, batchSize);
            (new Vector<float>(lx) * new Vector<float>(rx)
                + new Vector<float>(ly) * new Vector<float>(ry)
                + new Vector<float>(lz) * new Vector<float>(rz)).CopyTo(dots);
            ScatterReplicated(result, i, dots, batchSize);
        }

        for (; i < left.Length; i++)
        {
            var dot = Vector3.Dot(left[i], right[i]);
            result[i] = new Vector3(dot, dot, dot);
        }
    }

    public void Cross(Span<Vector3> left, Span<Vector3> right, Span<Vector3> result)
    {
        var i = 0;
        var simdLength = left.Length - left.Length % batchSize;
        Span<float> lx = stackalloc float[batchSize];
        Span<float> ly = stackalloc float[batchSize];
        Span<float> lz = stackalloc float[batchSize];
        Span<float> rx = stackalloc float[batchSize];
        Span<float> ry = stackalloc float[batchSize];
        Span<float> rz = stackalloc float[batchSize];
        Span<float> x = stackalloc float[batchSize];
        Span<float> y = stackalloc float[batchSize];
        Span<float> z = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(left, i, lx, ly, lz, batchSize);
            Gather(right, i, rx, ry, rz, batchSize);

            (new Vector<float>(ly) * new Vector<float>(rz) - new Vector<float>(lz) * new Vector<float>(ry)).CopyTo(x);
            (new Vector<float>(lz) * new Vector<float>(rx) - new Vector<float>(lx) * new Vector<float>(rz)).CopyTo(y);
            (new Vector<float>(lx) * new Vector<float>(ry) - new Vector<float>(ly) * new Vector<float>(rx)).CopyTo(z);
            Scatter(result, i, x, y, z, batchSize);
        }

        for (; i < left.Length; i++)
        {
            result[i] = Vector3.Cross(left[i], right[i]);
        }
    }

    public void Normalize(Span<Vector3> src, Span<Vector3> result)
    {
        var i = 0;
        var simdLength = src.Length - src.Length % batchSize;
        Span<float> x = stackalloc float[batchSize];
        Span<float> y = stackalloc float[batchSize];
        Span<float> z = stackalloc float[batchSize];
        Span<float> lengths = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(src, i, x, y, z, batchSize);

            var vx = new Vector<float>(x);
            var vy = new Vector<float>(y);
            var vz = new Vector<float>(z);
            Vector.SquareRoot(vx * vx + vy * vy + vz * vz).CopyTo(lengths);

            (vx / new Vector<float>(lengths)).CopyTo(x);
            (vy / new Vector<float>(lengths)).CopyTo(y);
            (vz / new Vector<float>(lengths)).CopyTo(z);
            Scatter(result, i, x, y, z, batchSize);
        }

        for (; i < src.Length; i++)
        {
            result[i] = Vector3.Normalize(src[i]);
        }
    }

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

    public void Reflect(Span<Vector3> src, Span<Vector3> normal, Span<Vector3> result)
    {
        var i = 0;
        var simdLength = src.Length - src.Length % batchSize;
        Span<float> sx = stackalloc float[batchSize];
        Span<float> sy = stackalloc float[batchSize];
        Span<float> sz = stackalloc float[batchSize];
        Span<float> nx = stackalloc float[batchSize];
        Span<float> ny = stackalloc float[batchSize];
        Span<float> nz = stackalloc float[batchSize];
        Span<float> dots = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(src, i, sx, sy, sz, batchSize);
            Gather(normal, i, nx, ny, nz, batchSize);

            var vsx = new Vector<float>(sx);
            var vsy = new Vector<float>(sy);
            var vsz = new Vector<float>(sz);
            var vnx = new Vector<float>(nx);
            var vny = new Vector<float>(ny);
            var vnz = new Vector<float>(nz);
            ((vsx * vnx + vsy * vny + vsz * vnz) + (vsx * vnx + vsy * vny + vsz * vnz)).CopyTo(dots);

            (vsx - vnx * new Vector<float>(dots)).CopyTo(sx);
            (vsy - vny * new Vector<float>(dots)).CopyTo(sy);
            (vsz - vnz * new Vector<float>(dots)).CopyTo(sz);
            Scatter(result, i, sx, sy, sz, batchSize);
        }

        for (; i < src.Length; i++)
        {
            result[i] = Vector3.Reflect(src[i], normal[i]);
        }
    }

    public void Refract(Span<Vector3> src, Span<Vector3> normal, Vector3 eta, Span<Vector3> result)
    {
        var etaRatio = eta.X;
        var i = 0;
        var simdLength = src.Length - src.Length % batchSize;
        Span<float> sx = stackalloc float[batchSize];
        Span<float> sy = stackalloc float[batchSize];
        Span<float> sz = stackalloc float[batchSize];
        Span<float> nx = stackalloc float[batchSize];
        Span<float> ny = stackalloc float[batchSize];
        Span<float> nz = stackalloc float[batchSize];
        Span<float> dots = stackalloc float[batchSize];
        Span<float> ks = stackalloc float[batchSize];
        Span<float> factors = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(src, i, sx, sy, sz, batchSize);
            Gather(normal, i, nx, ny, nz, batchSize);

            var vsx = new Vector<float>(sx);
            var vsy = new Vector<float>(sy);
            var vsz = new Vector<float>(sz);
            var vnx = new Vector<float>(nx);
            var vny = new Vector<float>(ny);
            var vnz = new Vector<float>(nz);
            (vsx * vnx + vsy * vny + vsz * vnz).CopyTo(dots);

            for (var lane = 0; lane < batchSize; lane++)
            {
                var dot = dots[lane];
                var k = 1f - etaRatio * etaRatio * (1f - dot * dot);
                ks[lane]      = k;
                factors[lane] = etaRatio * dot + (k < 0f ? 0f : MathF.Sqrt(k));
            }

            var vf = new Vector<float>(factors);
            (new Vector<float>(etaRatio) * vsx - vnx * vf).CopyTo(sx);
            (new Vector<float>(etaRatio) * vsy - vny * vf).CopyTo(sy);
            (new Vector<float>(etaRatio) * vsz - vnz * vf).CopyTo(sz);

            for (var lane = 0; lane < batchSize; lane++)
            {
                if (ks[lane] < 0f)
                {
                    sx[lane] = 0f;
                    sy[lane] = 0f;
                    sz[lane] = 0f;
                }
            }

            Scatter(result, i, sx, sy, sz, batchSize);
        }

        for (; i < src.Length; i++)
        {
            result[i] = RefractScalar(src[i], normal[i], etaRatio);
        }
    }

    public void MoveTowards(Span<Vector3> src, Span<Vector3> target, Span<float> maxDistanceDelta, Span<Vector3> result)
    {
        var i = 0;
        var simdLength = src.Length - src.Length % batchSize;
        Span<float> sx = stackalloc float[batchSize];
        Span<float> sy = stackalloc float[batchSize];
        Span<float> sz = stackalloc float[batchSize];
        Span<float> tx = stackalloc float[batchSize];
        Span<float> ty = stackalloc float[batchSize];
        Span<float> tz = stackalloc float[batchSize];
        Span<float> distances = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(src, i, sx, sy, sz, batchSize);
            Gather(target, i, tx, ty, tz, batchSize);

            var vsx = new Vector<float>(sx);
            var vsy = new Vector<float>(sy);
            var vsz = new Vector<float>(sz);
            var vtx = new Vector<float>(tx);
            var vty = new Vector<float>(ty);
            var vtz = new Vector<float>(tz);
            var vdx = vtx - vsx;
            var vdy = vty - vsy;
            var vdz = vtz - vsz;
            var vMaxDelta = new Vector<float>(maxDistanceDelta.Slice(i, batchSize));
            var vDistance = Vector.SquareRoot(vdx * vdx + vdy * vdy + vdz * vdz);
            vDistance.CopyTo(distances);

            var movedX = vsx + vdx / vDistance * vMaxDelta;
            var movedY = vsy + vdy / vDistance * vMaxDelta;
            var movedZ = vsz + vdz / vDistance * vMaxDelta;
            var useTargetMask = Vector.LessThanOrEqual(vDistance, vMaxDelta) | Vector.Equals(vDistance, Vector<float>.Zero);

            Vector.ConditionalSelect(useTargetMask, vtx, movedX).CopyTo(sx);
            Vector.ConditionalSelect(useTargetMask, vty, movedY).CopyTo(sy);
            Vector.ConditionalSelect(useTargetMask, vtz, movedZ).CopyTo(sz);
            Scatter(result, i, sx, sy, sz, batchSize);
        }

        for (; i < src.Length; i++)
        {
            result[i] = MoveTowardsScalar(src[i], target[i], maxDistanceDelta[i]);
        }
    }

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

    public void FaceForward(Span<Vector3> src, Span<Vector3> normal, Span<float> incident, Span<Vector3> result)
    {
        var i = 0;
        var simdLength = src.Length - src.Length % batchSize;
        Span<float> x = stackalloc float[batchSize];
        Span<float> y = stackalloc float[batchSize];
        Span<float> z = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(src, i, x, y, z, batchSize);
            var incidentVector = new Vector<float>(incident.Slice(i, batchSize));
            var mask = Vector.LessThan(incidentVector, Vector<float>.Zero);
            Vector.ConditionalSelect(mask, new Vector<float>(x), -new Vector<float>(x)).CopyTo(x);
            Vector.ConditionalSelect(mask, new Vector<float>(y), -new Vector<float>(y)).CopyTo(y);
            Vector.ConditionalSelect(mask, new Vector<float>(z), -new Vector<float>(z)).CopyTo(z);
            Scatter(result, i, x, y, z, batchSize);
        }

        for (; i < src.Length; i++)
        {
            result[i] = incident[i] < 0f ? src[i] : -src[i];
        }
    }

    public void FaceForward(Span<Vector3> src, Span<Vector3> normal, Span<Vector3> result)
    {
        var i = 0;
        var simdLength = src.Length - src.Length % batchSize;
        Span<float> sx = stackalloc float[batchSize];
        Span<float> sy = stackalloc float[batchSize];
        Span<float> sz = stackalloc float[batchSize];
        Span<float> nx = stackalloc float[batchSize];
        Span<float> ny = stackalloc float[batchSize];
        Span<float> nz = stackalloc float[batchSize];
        Span<float> dots = stackalloc float[batchSize];

        for (; i < simdLength; i += batchSize)
        {
            Gather(src, i, sx, sy, sz, batchSize);
            Gather(normal, i, nx, ny, nz, batchSize);
            (new Vector<float>(sx) * new Vector<float>(nx)
                + new Vector<float>(sy) * new Vector<float>(ny)
                + new Vector<float>(sz) * new Vector<float>(nz)).CopyTo(dots);

            var mask = Vector.LessThan(new Vector<float>(dots), Vector<float>.Zero);
            Vector.ConditionalSelect(mask, new Vector<float>(sx), -new Vector<float>(sx)).CopyTo(sx);
            Vector.ConditionalSelect(mask, new Vector<float>(sy), -new Vector<float>(sy)).CopyTo(sy);
            Vector.ConditionalSelect(mask, new Vector<float>(sz), -new Vector<float>(sz)).CopyTo(sz);
            Scatter(result, i, sx, sy, sz, batchSize);
        }

        for (; i < src.Length; i++)
        {
            result[i] = Vector3.Dot(normal[i], src[i]) < 0f ? src[i] : -src[i];
        }
    }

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

    private static void Scatter(Span<Vector3> destination, int start, ReadOnlySpan<float> x, ReadOnlySpan<float> y, ReadOnlySpan<float> z, int count)
    {
        for (var lane = 0; lane < count; lane++)
        {
            destination[start + lane] = new Vector3(x[lane], y[lane], z[lane]);
        }
    }

    private static void ScatterReplicated(Span<Vector3> destination, int start, ReadOnlySpan<float> values, int count)
    {
        for (var lane = 0; lane < count; lane++)
        {
            var value = values[lane];
            destination[start + lane] = new Vector3(value, value, value);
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

    public bool Supported => Vector.IsHardwareAccelerated;

    public void Dot(Span<Vector4> left, Span<Vector4> right, Span<Vector4> result)
    {
        var leftValues = MemoryMarshal.Cast<Vector4, float>(left);
        var rightValues = MemoryMarshal.Cast<Vector4, float>(right);
        var i = 0;
        var simdLength = left.Length - left.Length % vector4BatchSize;
        Span<float> productBuffer = stackalloc float[floatVectorSize];
        Span<float> dots = stackalloc float[vector4BatchSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            (new Vector<float>(leftValues.Slice(offset, floatVectorSize))
                * new Vector<float>(rightValues.Slice(offset, floatVectorSize))).CopyTo(productBuffer);
            SimdPackedFloatRunner.SumGroups(productBuffer, dots, 4, vector4BatchSize);
            WriteReplicatedScalars(dots, result, i, vector4BatchSize);
        }

        for (; i < left.Length; i++)
        {
            var dot = Vector4.Dot(left[i], right[i]);
            result[i] = new Vector4(dot, dot, dot, dot);
        }
    }

    public void Cross(Span<Vector4> left, Span<Vector4> right, Span<Vector4> result)
    {
        var leftValues = MemoryMarshal.Cast<Vector4, float>(left);
        var rightValues = MemoryMarshal.Cast<Vector4, float>(right);
        var resultValues = MemoryMarshal.Cast<Vector4, float>(result);
        var i = 0;
        var simdLength = left.Length - left.Length % vector4BatchSize;
        Span<float> leftBuffer = stackalloc float[floatVectorSize];
        Span<float> rightBuffer = stackalloc float[floatVectorSize];
        Span<float> crossBuffer = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            new Vector<float>(leftValues.Slice(offset, floatVectorSize)).CopyTo(leftBuffer);
            new Vector<float>(rightValues.Slice(offset, floatVectorSize)).CopyTo(rightBuffer);

            for (var lane = 0; lane < vector4BatchSize; lane++)
            {
                var quad = lane * 4;
                var cross = CrossScalar(
                    new Vector4(leftBuffer[quad], leftBuffer[quad + 1], leftBuffer[quad + 2], leftBuffer[quad + 3]),
                    new Vector4(rightBuffer[quad], rightBuffer[quad + 1], rightBuffer[quad + 2], rightBuffer[quad + 3]));
                crossBuffer[quad]     = cross.X;
                crossBuffer[quad + 1] = cross.Y;
                crossBuffer[quad + 2] = cross.Z;
                crossBuffer[quad + 3] = cross.W;
            }

            new Vector<float>(crossBuffer).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < left.Length; i++)
        {
            result[i] = CrossScalar(left[i], right[i]);
        }
    }

    public void Normalize(Span<Vector4> src, Span<Vector4> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector4, float>(src);
        var resultValues = MemoryMarshal.Cast<Vector4, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector4BatchSize;
        Span<float> squaredBuffer = stackalloc float[floatVectorSize];
        Span<float> lengths = stackalloc float[vector4BatchSize];
        Span<float> expandedLengths = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            var va = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            (va * va).CopyTo(squaredBuffer);
            SimdPackedFloatRunner.SumGroups(squaredBuffer, lengths, 4, vector4BatchSize);

            for (var lane = 0; lane < vector4BatchSize; lane++)
            {
                lengths[lane] = MathF.Sqrt(lengths[lane]);
            }

            SimdPackedFloatRunner.ExpandGroups(lengths, expandedLengths, 4, vector4BatchSize);
            (va / new Vector<float>(expandedLengths)).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = Vector4.Normalize(src[i]);
        }
    }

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

    public void Reflect(Span<Vector4> src, Span<Vector4> normal, Span<Vector4> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector4, float>(src);
        var normalValues = MemoryMarshal.Cast<Vector4, float>(normal);
        var resultValues = MemoryMarshal.Cast<Vector4, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector4BatchSize;
        Span<float> productBuffer = stackalloc float[floatVectorSize];
        Span<float> dots = stackalloc float[vector4BatchSize];
        Span<float> expandedDots = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var vn = new Vector<float>(normalValues.Slice(offset, floatVectorSize));
            (vs * vn).CopyTo(productBuffer);
            SimdPackedFloatRunner.SumGroups(productBuffer, dots, 4, vector4BatchSize);
            for (var lane = 0; lane < vector4BatchSize; lane++) dots[lane] += dots[lane];
            SimdPackedFloatRunner.ExpandGroups(dots, expandedDots, 4, vector4BatchSize);
            (vs - vn * new Vector<float>(expandedDots)).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = ReflectScalar(src[i], normal[i]);
        }
    }

    public void Refract(Span<Vector4> src, Span<Vector4> normal, Vector4 eta, Span<Vector4> result)
    {
        var etaRatio = eta.X;
        var srcValues = MemoryMarshal.Cast<Vector4, float>(src);
        var normalValues = MemoryMarshal.Cast<Vector4, float>(normal);
        var resultValues = MemoryMarshal.Cast<Vector4, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector4BatchSize;
        Span<float> productBuffer = stackalloc float[floatVectorSize];
        Span<float> dots = stackalloc float[vector4BatchSize];
        Span<float> ks = stackalloc float[vector4BatchSize];
        Span<float> factors = stackalloc float[vector4BatchSize];
        Span<float> expandedFactors = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var vn = new Vector<float>(normalValues.Slice(offset, floatVectorSize));
            (vs * vn).CopyTo(productBuffer);
            SimdPackedFloatRunner.SumGroups(productBuffer, dots, 4, vector4BatchSize);

            for (var lane = 0; lane < vector4BatchSize; lane++)
            {
                var dot = dots[lane];
                var k = 1f - etaRatio * etaRatio * (1f - dot * dot);
                ks[lane]      = k;
                factors[lane] = etaRatio * dot + (k < 0f ? 0f : MathF.Sqrt(k));
            }

            SimdPackedFloatRunner.ExpandGroups(factors, expandedFactors, 4, vector4BatchSize);
            var refracted = new Vector<float>(etaRatio) * vs - vn * new Vector<float>(expandedFactors);
            var mask = SimdPackedFloatRunner.BuildNegativeMask(ks, 4, vector4BatchSize);
            Vector.ConditionalSelect(mask, Vector<float>.Zero, refracted).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = RefractScalar(src[i], normal[i], etaRatio);
        }
    }

    public void MoveTowards(Span<Vector4> src, Span<Vector4> target, Span<float> maxDistanceDelta, Span<Vector4> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector4, float>(src);
        var targetValues = MemoryMarshal.Cast<Vector4, float>(target);
        var resultValues = MemoryMarshal.Cast<Vector4, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector4BatchSize;
        Span<float> squaredBuffer = stackalloc float[floatVectorSize];
        Span<float> distances = stackalloc float[vector4BatchSize];
        Span<float> expandedDistances = stackalloc float[floatVectorSize];
        Span<float> expandedMaxDelta = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var vt = new Vector<float>(targetValues.Slice(offset, floatVectorSize));
            var vd = vt - vs;
            (vd * vd).CopyTo(squaredBuffer);
            SimdPackedFloatRunner.SumGroups(squaredBuffer, distances, 4, vector4BatchSize);
            for (var lane = 0; lane < vector4BatchSize; lane++) distances[lane] = MathF.Sqrt(distances[lane]);
            SimdPackedFloatRunner.ExpandGroups(distances, expandedDistances, 4, vector4BatchSize);
            SimdPackedFloatRunner.ExpandGroups(maxDistanceDelta.Slice(i, vector4BatchSize), expandedMaxDelta, 4, vector4BatchSize);

            var vDistance = new Vector<float>(expandedDistances);
            var vMaxDelta = new Vector<float>(expandedMaxDelta);
            var moved = vs + vd / vDistance * vMaxDelta;
            var useTargetMask = Vector.LessThanOrEqual(vDistance, vMaxDelta) | Vector.Equals(vDistance, Vector<float>.Zero);
            Vector.ConditionalSelect(useTargetMask, vt, moved).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = MoveTowardsScalar(src[i], target[i], maxDistanceDelta[i]);
        }
    }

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

    public void FaceForward(Span<Vector4> src, Span<Vector4> normal, Span<float> incident, Span<Vector4> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector4, float>(src);
        var resultValues = MemoryMarshal.Cast<Vector4, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector4BatchSize;
        Span<float> expandedIncident = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            SimdPackedFloatRunner.ExpandGroups(incident.Slice(i, vector4BatchSize), expandedIncident, 4, vector4BatchSize);
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            var mask = Vector.LessThan(new Vector<float>(expandedIncident), Vector<float>.Zero);
            Vector.ConditionalSelect(mask, vs, -vs).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = incident[i] < 0f ? src[i] : -src[i];
        }
    }

    public void FaceForward(Span<Vector4> src, Span<Vector4> normal, Span<Vector4> result)
    {
        var srcValues = MemoryMarshal.Cast<Vector4, float>(src);
        var normalValues = MemoryMarshal.Cast<Vector4, float>(normal);
        var resultValues = MemoryMarshal.Cast<Vector4, float>(result);
        var i = 0;
        var simdLength = src.Length - src.Length % vector4BatchSize;
        Span<float> productBuffer = stackalloc float[floatVectorSize];
        Span<float> dots = stackalloc float[vector4BatchSize];
        Span<float> expandedDots = stackalloc float[floatVectorSize];

        for (; i < simdLength; i += vector4BatchSize)
        {
            var offset = i * 4;
            (new Vector<float>(srcValues.Slice(offset, floatVectorSize)) * new Vector<float>(normalValues.Slice(offset, floatVectorSize))).CopyTo(productBuffer);
            SimdPackedFloatRunner.SumGroups(productBuffer, dots, 4, vector4BatchSize);
            SimdPackedFloatRunner.ExpandGroups(dots, expandedDots, 4, vector4BatchSize);
            var mask = Vector.LessThan(new Vector<float>(expandedDots), Vector<float>.Zero);
            var vs = new Vector<float>(srcValues.Slice(offset, floatVectorSize));
            Vector.ConditionalSelect(mask, vs, -vs).CopyTo(resultValues.Slice(offset, floatVectorSize));
        }

        for (; i < src.Length; i++)
        {
            result[i] = Vector4.Dot(normal[i], src[i]) < 0f ? src[i] : -src[i];
        }
    }

    private static void WriteReplicatedScalars(ReadOnlySpan<float> source, Span<Vector4> destination, int startIndex, int count)
    {
        for (var lane = 0; lane < count; lane++)
        {
            var value = source[lane];
            destination[startIndex + lane] = new Vector4(value, value, value, value);
        }
    }

    private static Vector4 CrossScalar(Vector4 left, Vector4 right)
    {
        return new Vector4(
            left.Y * right.Z - left.Z * right.Y,
            left.Z * right.X - left.X * right.Z,
            left.X * right.Y - left.Y * right.X,
            0f);
    }

    private static Vector4 ReflectScalar(Vector4 src, Vector4 normal)
    {
        var dot = Vector4.Dot(src, normal);
        return src - normal * (2f * dot);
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
