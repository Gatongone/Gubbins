using System.Numerics;
using System.Runtime.CompilerServices;

namespace Gubbins.Span;

/// <summary>
/// Serial span operation.
/// </summary>
public sealed class SerialNumberOperation<T> : ISpanNumberOperation<T>, ISpanEquals<T>, ISpanCompare<T>  where T : unmanaged
{
    public bool Supported => true;

    /// <inheritdoc/>
    public void Add(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, AddKernel<T>>(src, operand, result, SpanExecution.Serial);

    /// <inheritdoc/>
    public void Subtract(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, SubtractKernel<T>>(src, operand, result, SpanExecution.Serial);

    /// <inheritdoc/>
    public void Multiply(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, MultiplyKernel<T>>(src, operand, result, SpanExecution.Serial);

    /// <inheritdoc/>
    public void Divide(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, DivideKernel<T>>(src, operand, result, SpanExecution.Serial);

    /// <inheritdoc/>
    public void Modulo(Span<T> src, T operand, Span<T> result) => SpanKernel.Map<T, ModuloKernel<T>>(src, operand, result, SpanExecution.Serial);

    /// <inheritdoc />
    public void Max(Span<T> left, Span<T> right, Span<T> result) => SpanKernel.MapPair<T, MaxKernel<T>>(left, right, result, SpanExecution.Serial);

    /// <inheritdoc />
    public T GetMax(Span<T> src)
    {
        var max = src[0];
        for (var index = 1; index < src.Length; index++)
        {
            var cur = src[index];
            if (Operations<T>.GreaterThan(cur, max))
            {
                max = cur;
            }
        }

        return max;
    }

    /// <inheritdoc />
    public void Min(Span<T> left, Span<T> right, Span<T> result) => SpanKernel.MapPair<T, MinKernel<T>>(left, right, result, SpanExecution.Serial);

    /// <inheritdoc />
    public T GetMin(Span<T> src)
    {
        var min = src[0];
        for (var index = 1; index < src.Length; index++)
        {
            var cur = src[index];
            if (Operations<T>.LessThan(cur, min))
            {
                min = cur;
            }
        }

        return min;
    }

    /// <inheritdoc />
    public bool EqualsAll(ReadOnlySpan<T> left, ReadOnlySpan<T> right)
    {
        if (left.Length != right.Length)
        {
            return false;
        }

        for (var i = 0; i < left.Length; i++)
        {
            if (!Operations<T>.Equals(left[i], right[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public bool EqualsAny(ReadOnlySpan<T> left, ReadOnlySpan<T> right)
    {
        var length = Math.Min(left.Length, right.Length);
        for (var i = 0; i < length; i++)
        {
            if (Operations<T>.Equals(left[i], right[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public int Compare(ReadOnlySpan<T> left, ReadOnlySpan<T> right)
    {
        var length = Math.Min(left.Length, right.Length);
        for (var i = 0; i < length; i++)
        {
            if (Operations<T>.LessThan(left[i], right[i]))
            {
                return -1;
            }

            if (Operations<T>.GreaterThan(left[i], right[i]))
            {
                return 1;
            }
        }

        return left.Length.CompareTo(right.Length);
    }

    /// <inheritdoc />
    public void Compare(Span<T> left, Span<T> right, Span<int> result)
    {
        Operations<T>.ValidateCompare(left, right, result);
        for (var i = 0; i < left.Length; i++)
        {
            result[i] = CompareElement(left[i], right[i]);
        }
    }

    /// <inheritdoc />
    public void Equals(Span<T> left, Span<T> right, Span<bool> result)
    {
        Operations<T>.ValidateMask(left, right, result);
        for (var i = 0; i < left.Length; i++)
        {
            result[i] = Operations<T>.Equals(left[i], right[i]);
        }
    }

    /// <inheritdoc />
    public void NotEquals(Span<T> left, Span<T> right, Span<bool> result)
    {
        Operations<T>.ValidateMask(left, right, result);
        for (var i = 0; i < left.Length; i++)
        {
            result[i] = Operations<T>.NotEquals(left[i], right[i]);
        }
    }

    /// <inheritdoc />
    public void GreaterThan(Span<T> left, Span<T> right, Span<bool> result)
    {
        Operations<T>.ValidateMask(left, right, result);
        for (var i = 0; i < left.Length; i++)
        {
            result[i] = Operations<T>.GreaterThan(left[i], right[i]);
        }
    }

    /// <inheritdoc />
    public void GreaterThanOrEquals(Span<T> left, Span<T> right, Span<bool> result)
    {
        Operations<T>.ValidateMask(left, right, result);
        for (var i = 0; i < left.Length; i++)
        {
            result[i] = Operations<T>.GreaterThanOrEquals(left[i], right[i]);
        }
    }

    /// <inheritdoc />
    public void LessThan(Span<T> left, Span<T> right, Span<bool> result)
    {
        Operations<T>.ValidateMask(left, right, result);
        for (var i = 0; i < left.Length; i++)
        {
            result[i] = Operations<T>.LessThan(left[i], right[i]);
        }
    }

    /// <inheritdoc />
    public void LessThanOrEquals(Span<T> left, Span<T> right, Span<bool> result)
    {
        Operations<T>.ValidateMask(left, right, result);
        for (var i = 0; i < left.Length; i++)
        {
            result[i] = Operations<T>.LessThanOrEquals(left[i], right[i]);
        }
    }

    /// <inheritdoc />
    public void AddMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, AddKernel<T>>(src, operand, result, mask, SpanExecution.Serial);

    /// <inheritdoc />
    public void SubtractMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, SubtractKernel<T>>(src, operand, result, mask, SpanExecution.Serial);

    /// <inheritdoc />
    public void MultiplyMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, MultiplyKernel<T>>(src, operand, result, mask, SpanExecution.Serial);

    /// <inheritdoc />
    public void DivideMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, DivideKernel<T>>(src, operand, result, mask, SpanExecution.Serial);

    /// <inheritdoc />
    public void ModuloMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapMasked<T, ModuloKernel<T>>(src, operand, result, mask, SpanExecution.Serial);

    /// <inheritdoc />
    public void MaxMasked(Span<T> left, Span<T> right, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapPairMasked<T, MaxKernel<T>>(left, right, result, mask, SpanExecution.Serial);

    /// <inheritdoc />
    public void MinMasked(Span<T> left, Span<T> right, Span<T> result, ReadOnlySpan<bool> mask)
        => SpanKernel.MapPairMasked<T, MinKernel<T>>(left, right, result, mask, SpanExecution.Serial);

    /// <summary>-1, 0 or 1 for one element pair; unordered values such as NaN compare as equal.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int CompareElement(T left, T right)
        => Operations<T>.LessThan(left, right) ? -1 : Operations<T>.GreaterThan(left, right) ? 1 : 0;
}

/// <summary>
/// Serial span operation.
/// </summary>
public sealed class SerialIntOperation : ISpanShift<int>
{
    /// <inheritdoc/>
    public bool Supported => true;

#if NET7_0_OR_GREATER

    /// <inheritdoc />
    public void ShiftLeft(Span<int> src, int count, Span<int> result) =>
        ShiftSpanRunner<int>.Run<SimdShiftOps.IntShiftLeft>(src, count, result, static (v, c) => v << c, SpanExecution.Serial);

    /// <inheritdoc />
    public void ShiftRight(Span<int> src, int count, Span<int> result) =>
        ShiftSpanRunner<int>.Run<SimdShiftOps.IntShiftRightArithmetic>(src, count, result, static (v, c) => v >> c, SpanExecution.Serial);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<int>.RunMasked<SimdShiftOps.IntShiftLeft>(src, count, result, mask, static (v, c) => v << c, SpanExecution.Serial);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<int>.RunMasked<SimdShiftOps.IntShiftRightArithmetic>(src, count, result, mask, static (v, c) => v >> c, SpanExecution.Serial);

#else
    /// <inheritdoc/>
    public void ShiftLeft(Span<int> src, int count, Span<int> result)
    {
        for (var i = 0; i < src.Length; i++)
            result[i] = src[i] << count;
    }

    /// <inheritdoc/>
    public void ShiftRight(Span<int> src, int count, Span<int> result)
    {
        for (var i = 0; i < src.Length; i++)
            result[i] = src[i] >> count;
    }

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask) =>
        Operations<int>.RunMaskedShift(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<int> src, int count, Span<int> result, ReadOnlySpan<bool> mask) =>
        Operations<int>.RunMaskedShift(src, count, result, mask, static (v, c) => v >> c);
#endif
}

/// <summary>
/// Serial span operation.
/// </summary>
public sealed class SerialUintOperation : ISpanShift<uint>
{
    /// <inheritdoc/>
    public bool Supported => true;

#if NET7_0_OR_GREATER

    /// <inheritdoc />
    public void ShiftLeft(Span<uint> src, int count, Span<uint> result) =>
        ShiftSpanRunner<uint>.Run<SimdShiftOps.UintShiftLeft>(src, count, result, static (v, c) => v << c, SpanExecution.Serial);

    /// <inheritdoc />
    public void ShiftRight(Span<uint> src, int count, Span<uint> result) =>
        ShiftSpanRunner<uint>.Run<SimdShiftOps.UintShiftRightLogical>(src, count, result, static (v, c) => v >> c, SpanExecution.Serial);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<uint>.RunMasked<SimdShiftOps.UintShiftLeft>(src, count, result, mask, static (v, c) => v << c, SpanExecution.Serial);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<uint>.RunMasked<SimdShiftOps.UintShiftRightLogical>(src, count, result, mask, static (v, c) => v >> c, SpanExecution.Serial);

#else
    /// <inheritdoc/>
    public void ShiftLeft(Span<uint> src, int count, Span<uint> result)
    {
        for (var i = 0; i < src.Length; i++)
            result[i] = src[i] << count;
    }

    /// <inheritdoc/>
    public void ShiftRight(Span<uint> src, int count, Span<uint> result)
    {
        for (var i = 0; i < src.Length; i++)
            result[i] = src[i] >> count;
    }

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask) =>
        Operations<uint>.RunMaskedShift(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<uint> src, int count, Span<uint> result, ReadOnlySpan<bool> mask) =>
        Operations<uint>.RunMaskedShift(src, count, result, mask, static (v, c) => v >> c);
#endif
}

/// <summary>
/// Serial span operation.
/// </summary>
public sealed class SerialLongOperation : ISpanShift<long>
{
    /// <inheritdoc/>
    public bool Supported => true;

#if NET7_0_OR_GREATER

    /// <inheritdoc />
    public void ShiftLeft(Span<long> src, int count, Span<long> result) =>
        ShiftSpanRunner<long>.Run<SimdShiftOps.LongShiftLeft>(src, count, result, static (v, c) => v << c, SpanExecution.Serial);

    /// <inheritdoc />
    public void ShiftRight(Span<long> src, int count, Span<long> result) =>
        ShiftSpanRunner<long>.Run<SimdShiftOps.LongShiftRightArithmetic>(src, count, result, static (v, c) => v >> c, SpanExecution.Serial);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<long>.RunMasked<SimdShiftOps.LongShiftLeft>(src, count, result, mask, static (v, c) => v << c, SpanExecution.Serial);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<long>.RunMasked<SimdShiftOps.LongShiftRightArithmetic>(src, count, result, mask, static (v, c) => v >> c, SpanExecution.Serial);

#else
    /// <inheritdoc/>
    public void ShiftLeft(Span<long> src, int count, Span<long> result)
    {
        for (var i = 0; i < src.Length; i++)
            result[i] = src[i] << count;
    }

    /// <inheritdoc/>
    public void ShiftRight(Span<long> src, int count, Span<long> result)
    {
        for (var i = 0; i < src.Length; i++)
            result[i] = src[i] >> count;
    }

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask) =>
        Operations<long>.RunMaskedShift(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<long> src, int count, Span<long> result, ReadOnlySpan<bool> mask) =>
        Operations<long>.RunMaskedShift(src, count, result, mask, static (v, c) => v >> c);
#endif
}

/// <summary>
/// Serial span operation.
/// </summary>
public sealed class SerialUlongOperation : ISpanShift<ulong>
{
    /// <inheritdoc/>
    public bool Supported => true;

#if NET7_0_OR_GREATER

    /// <inheritdoc />
    public void ShiftLeft(Span<ulong> src, int count, Span<ulong> result) =>
        ShiftSpanRunner<ulong>.Run<SimdShiftOps.UlongShiftLeft>(src, count, result, static (v, c) => v << c, SpanExecution.Serial);

    /// <inheritdoc />
    public void ShiftRight(Span<ulong> src, int count, Span<ulong> result) =>
        ShiftSpanRunner<ulong>.Run<SimdShiftOps.UlongShiftRightLogical>(src, count, result, static (v, c) => v >> c, SpanExecution.Serial);

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<ulong>.RunMasked<SimdShiftOps.UlongShiftLeft>(src, count, result, mask, static (v, c) => v << c, SpanExecution.Serial);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask) =>
        ShiftSpanRunner<ulong>.RunMasked<SimdShiftOps.UlongShiftRightLogical>(src, count, result, mask, static (v, c) => v >> c, SpanExecution.Serial);

#else
    /// <inheritdoc/>
    public void ShiftLeft(Span<ulong> src, int count, Span<ulong> result)
    {
        for (var i = 0; i < src.Length; i++)
            result[i] = src[i] << count;
    }

    /// <inheritdoc/>
    public void ShiftRight(Span<ulong> src, int count, Span<ulong> result)
    {
        for (var i = 0; i < src.Length; i++)
            result[i] = src[i] >> count;
    }

    /// <inheritdoc/>
    public void ShiftLeftMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask) =>
        Operations<ulong>.RunMaskedShift(src, count, result, mask, static (v, c) => v << c);

    /// <inheritdoc/>
    public void ShiftRightMasked(Span<ulong> src, int count, Span<ulong> result, ReadOnlySpan<bool> mask) =>
        Operations<ulong>.RunMaskedShift(src, count, result, mask, static (v, c) => v >> c);
#endif
}

/// <summary>
/// Serial span operation.
/// </summary>
public sealed class SerialFloatOperation : ISpanRealOperation<float>
{
    /// <inheritdoc />
    public bool Supported => true;

    /// <inheritdoc />
    public void Sqrt(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Sqrt>(src, result, MathF.Sqrt, SpanExecution.Serial);

    /// <inheritdoc />
    public void Ceiling(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Ceiling>(src, result, MathF.Ceiling, SpanExecution.Serial);

    /// <inheritdoc />
    public void Floor(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Floor>(src, result, MathF.Floor, SpanExecution.Serial);

    /// <inheritdoc />
    public void Clamp(Span<float> src, Span<float> min, Span<float> max, Span<float> result) =>
        RealSpanRunner<float>.RunTernary<SimdFloatOps.Clamp>(src, min, max, result, static (v, mn, mx) => MathF.Min(MathF.Max(v, mn), mx), SpanExecution.Serial);

    /// <inheritdoc />
    public void Clamp(Span<float> src, float min, float max, Span<float> result) =>
        RealSpanRunner<float>.RunUnaryWithTwoScalars<SimdFloatOps.Clamp>(src, min, max, result, static (v, mn, mx) => MathF.Min(MathF.Max(v, mn), mx), SpanExecution.Serial);

    /// <inheritdoc />
    public void Lerp(Span<float> x, Span<float> y, Span<float> amount, Span<float> result) =>
        RealSpanRunner<float>.RunTernary<SimdFloatOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t, SpanExecution.Serial);

    /// <inheritdoc />
    public void Lerp(Span<float> x, float y, Span<float> amount, Span<float> result) =>
        RealSpanRunner<float>.RunTernaryMiddleScalar<SimdFloatOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t, SpanExecution.Serial);

    /// <inheritdoc />
    public void Hypot(Span<float> x, Span<float> y, Span<float> result) =>
        RealSpanRunner<float>.RunBinary<SimdFloatOps.Hypot>(x, y, result, static (a, b) => MathF.Sqrt(a * a + b * b), SpanExecution.Serial);

    /// <inheritdoc />
    public void Hypot(Span<float> x, float y, Span<float> result) =>
        RealSpanRunner<float>.RunBinaryRightScalar<SimdFloatOps.Hypot>(x, y, result, static (a, b) => MathF.Sqrt(a * a + b * b), SpanExecution.Serial);

    /// <inheritdoc />
    public void Pow(Span<float> src, float exponent, Span<float> result) =>
        RealSpanRunner<float>.RunBinaryRightScalar<SimdFloatOps.Pow>(src, exponent, result, MathF.Pow, SpanExecution.Serial);

    /// <inheritdoc />
    public void Pow(Span<float> src, Span<float> exponent, Span<float> result) =>
        RealSpanRunner<float>.RunBinary<SimdFloatOps.Pow>(src, exponent, result, MathF.Pow, SpanExecution.Serial);

    /// <inheritdoc />
    public void Round(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Round>(src, result, MathF.Round, SpanExecution.Serial);

    /// <inheritdoc />
    public void Exp(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Exp>(src, result, MathF.Exp, SpanExecution.Serial);

    /// <inheritdoc />
    public void Log(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Log>(src, result, MathF.Log, SpanExecution.Serial);

    /// <inheritdoc />
    public void Truncate(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Truncate>(src, result, MathF.Truncate, SpanExecution.Serial);

    /// <inheritdoc />
    public void Sin(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Sin>(src, result, MathF.Sin, SpanExecution.Serial);

    /// <inheritdoc />
    public void Cos(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Cos>(src, result, MathF.Cos, SpanExecution.Serial);

    /// <inheritdoc />
    public void Tan(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Tan>(src, result, MathF.Tan, SpanExecution.Serial);

    /// <inheritdoc />
    public void Sinh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Sinh>(src, result, MathF.Sinh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Cosh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Cosh>(src, result, MathF.Cosh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Tanh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Tanh>(src, result, MathF.Tanh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Asin(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Asin>(src, result, MathF.Asin, SpanExecution.Serial);

    /// <inheritdoc />
    public void Acos(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Acos>(src, result, MathF.Acos, SpanExecution.Serial);

    /// <inheritdoc />
    public void Atan(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Atan>(src, result, MathF.Atan, SpanExecution.Serial);

    /// <inheritdoc />
    public void Asinh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Asinh>(src, result, MathF.Asinh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Acosh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Acosh>(src, result, MathF.Acosh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Atanh(Span<float> src, Span<float> result) =>
        RealSpanRunner<float>.RunUnary<SimdFloatOps.Atanh>(src, result, MathF.Atanh, SpanExecution.Serial);
}

/// <summary>
/// Serial span operation.
/// </summary>
public sealed class SerialDoubleOperation : ISpanRealOperation<double>
{
    /// <inheritdoc />
    public bool Supported => true;

    /// <inheritdoc />
    public void Sqrt(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Sqrt>(src, result, Math.Sqrt, SpanExecution.Serial);

    /// <inheritdoc />
    public void Ceiling(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Ceiling>(src, result, Math.Ceiling, SpanExecution.Serial);

    /// <inheritdoc />
    public void Floor(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Floor>(src, result, Math.Floor, SpanExecution.Serial);

    /// <inheritdoc />
    public void Clamp(Span<double> src, Span<double> min, Span<double> max, Span<double> result) =>
        RealSpanRunner<double>.RunTernary<SimdDoubleOps.Clamp>(src, min, max, result, Math.Clamp, SpanExecution.Serial);

    /// <inheritdoc />
    public void Clamp(Span<double> src, double min, double max, Span<double> result) =>
        RealSpanRunner<double>.RunUnaryWithTwoScalars<SimdDoubleOps.Clamp>(src, min, max, result, Math.Clamp, SpanExecution.Serial);

    /// <inheritdoc />
    public void Lerp(Span<double> x, Span<double> y, Span<double> amount, Span<double> result) =>
        RealSpanRunner<double>.RunTernary<SimdDoubleOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t, SpanExecution.Serial);

    /// <inheritdoc />
    public void Lerp(Span<double> x, double y, Span<double> amount, Span<double> result) =>
        RealSpanRunner<double>.RunTernaryMiddleScalar<SimdDoubleOps.Lerp>(x, y, amount, result, static (a, b, t) => a * (1 - t) + b * t, SpanExecution.Serial);

    /// <inheritdoc />
    public void Hypot(Span<double> x, Span<double> y, Span<double> result) =>
        RealSpanRunner<double>.RunBinary<SimdDoubleOps.Hypot>(x, y, result, static (a, b) => Math.Sqrt(a * a + b * b), SpanExecution.Serial);

    /// <inheritdoc />
    public void Hypot(Span<double> x, double y, Span<double> result) =>
        RealSpanRunner<double>.RunBinaryRightScalar<SimdDoubleOps.Hypot>(x, y, result, static (a, b) => Math.Sqrt(a * a + b * b), SpanExecution.Serial);

    /// <inheritdoc />
    public void Pow(Span<double> src, double exponent, Span<double> result) =>
        RealSpanRunner<double>.RunBinaryRightScalar<SimdDoubleOps.Pow>(src, exponent, result, Math.Pow, SpanExecution.Serial);

    /// <inheritdoc />
    public void Pow(Span<double> src, Span<double> exponent, Span<double> result) =>
        RealSpanRunner<double>.RunBinary<SimdDoubleOps.Pow>(src, exponent, result, Math.Pow, SpanExecution.Serial);

    /// <inheritdoc />
    public void Round(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Round>(src, result, Math.Round, SpanExecution.Serial);

    /// <inheritdoc />
    public void Exp(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Exp>(src, result, Math.Exp, SpanExecution.Serial);

    /// <inheritdoc />
    public void Log(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Log>(src, result, Math.Log, SpanExecution.Serial);

    /// <inheritdoc />
    public void Truncate(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Truncate>(src, result, Math.Truncate, SpanExecution.Serial);

    /// <inheritdoc />
    public void Sin(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Sin>(src, result, Math.Sin, SpanExecution.Serial);

    /// <inheritdoc />
    public void Cos(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Cos>(src, result, Math.Cos, SpanExecution.Serial);

    /// <inheritdoc />
    public void Tan(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Tan>(src, result, Math.Tan, SpanExecution.Serial);

    /// <inheritdoc />
    public void Sinh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Sinh>(src, result, Math.Sinh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Cosh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Cosh>(src, result, Math.Cosh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Tanh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Tanh>(src, result, Math.Tanh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Asin(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Asin>(src, result, Math.Asin, SpanExecution.Serial);

    /// <inheritdoc />
    public void Acos(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Acos>(src, result, Math.Acos, SpanExecution.Serial);

    /// <inheritdoc />
    public void Atan(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Atan>(src, result, Math.Atan, SpanExecution.Serial);

    /// <inheritdoc />
    public void Asinh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Asinh>(src, result, Math.Asinh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Acosh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Acosh>(src, result, Math.Acosh, SpanExecution.Serial);

    /// <inheritdoc />
    public void Atanh(Span<double> src, Span<double> result) =>
        RealSpanRunner<double>.RunUnary<SimdDoubleOps.Atanh>(src, result, Math.Atanh, SpanExecution.Serial);
}

internal sealed class SerialVector2Operation : ISpanVectorOperation<Vector2>
{
    public bool Supported => true;

    public void Dot(Span<Vector2> left, Span<Vector2> right, Span<Vector2> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            var dot = Vector2.Dot(left[i], right[i]);
            result[i] = new Vector2(dot, dot);
        }
    }

    public void Cross(Span<Vector2> left, Span<Vector2> right, Span<Vector2> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            var l = left[i];
            var r = right[i];
            var cross = l.X * r.Y - l.Y * r.X;
            result[i] = new Vector2(cross, cross);
        }
    }

    public void Normalize(Span<Vector2> src, Span<Vector2> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector2.Normalize(src[i]);
        }
    }

    public void Length(Span<Vector2> src, Span<float> result)
    {
        LengthSquared(src, result);
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MathF.Sqrt(result[i]);
        }
    }

    public void LengthSquared(Span<Vector2> src, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = src[i].LengthSquared();
        }
    }

    public void Distance(Span<Vector2> left, Span<Vector2> right, Span<float> result)
    {
        DistanceSquared(left, right, result);
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MathF.Sqrt(result[i]);
        }
    }

    public void DistanceSquared(Span<Vector2> left, Span<Vector2> right, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector2.DistanceSquared(left[i], right[i]);
        }
    }

    public void Angle(Span<Vector2> left, Span<Vector2> right, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            var l = left[i];
            var r = right[i];
            var denominator = l.Length() * r.Length();
            result[i] = denominator <= 0f ? 0f : MathF.Acos(Math.Clamp(Vector2.Dot(l, r) / denominator, -1f, 1f));
        }
    }

    public void Reflect(Span<Vector2> src, Span<Vector2> normal, Span<Vector2> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector2.Reflect(src[i], normal[i]);
        }
    }

    public void Refract(Span<Vector2> src, Span<Vector2> normal, Vector2 eta, Span<Vector2> result)
    {
        var etaRatio = eta.X;
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = RefractScalar(src[i], normal[i], etaRatio);
        }
    }

    public void FaceForward(Span<Vector2> src, Span<Vector2> normal, Span<float> incident, Span<Vector2> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = incident[i] < 0f ? src[i] : -src[i];
        }
    }

    public void FaceForward(Span<Vector2> src, Span<Vector2> normal, Span<Vector2> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector2.Dot(normal[i], src[i]) < 0f ? src[i] : -src[i];
        }
    }

    public void MoveTowards(Span<Vector2> src, Span<Vector2> target, Span<float> maxDistanceDelta, Span<Vector2> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MoveTowardsScalar(src[i], target[i], maxDistanceDelta[i]);
        }
    }

    private static Vector2 RefractScalar(Vector2 incident, Vector2 normal, float eta)
    {
        var dot = Vector2.Dot(normal, incident);
        var k = 1f - eta * eta * (1f - dot * dot);
        return k < 0f ? Vector2.Zero : eta * incident - (eta * dot + MathF.Sqrt(k)) * normal;
    }

    private static Vector2 MoveTowardsScalar(Vector2 current, Vector2 target, float maxDistanceDelta)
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

internal sealed class SerialVector3Operation : ISpanVectorOperation<Vector3>
{
    public bool Supported => true;

    public void Dot(Span<Vector3> left, Span<Vector3> right, Span<Vector3> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            var dot = Vector3.Dot(left[i], right[i]);
            result[i] = new Vector3(dot, dot, dot);
        }
    }

    public void Cross(Span<Vector3> left, Span<Vector3> right, Span<Vector3> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector3.Cross(left[i], right[i]);
        }
    }

    public void Normalize(Span<Vector3> src, Span<Vector3> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector3.Normalize(src[i]);
        }
    }

    public void Length(Span<Vector3> src, Span<float> result)
    {
        LengthSquared(src, result);
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MathF.Sqrt(result[i]);
        }
    }

    public void LengthSquared(Span<Vector3> src, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = src[i].LengthSquared();
        }
    }

    public void Distance(Span<Vector3> left, Span<Vector3> right, Span<float> result)
    {
        DistanceSquared(left, right, result);
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MathF.Sqrt(result[i]);
        }
    }

    public void DistanceSquared(Span<Vector3> left, Span<Vector3> right, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector3.DistanceSquared(left[i], right[i]);
        }
    }

    public void Angle(Span<Vector3> left, Span<Vector3> right, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            var l = left[i];
            var r = right[i];
            var denominator = l.Length() * r.Length();
            result[i] = denominator <= 0f ? 0f : MathF.Acos(Math.Clamp(Vector3.Dot(l, r) / denominator, -1f, 1f));
        }
    }

    public void Reflect(Span<Vector3> src, Span<Vector3> normal, Span<Vector3> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector3.Reflect(src[i], normal[i]);
        }
    }

    public void Refract(Span<Vector3> src, Span<Vector3> normal, Vector3 eta, Span<Vector3> result)
    {
        var etaRatio = eta.X;
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = RefractScalar(src[i], normal[i], etaRatio);
        }
    }

    public void FaceForward(Span<Vector3> src, Span<Vector3> normal, Span<float> incident, Span<Vector3> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = incident[i] < 0f ? src[i] : -src[i];
        }
    }

    public void FaceForward(Span<Vector3> src, Span<Vector3> normal, Span<Vector3> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector3.Dot(normal[i], src[i]) < 0f ? src[i] : -src[i];
        }
    }

    public void MoveTowards(Span<Vector3> src, Span<Vector3> target, Span<float> maxDistanceDelta, Span<Vector3> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MoveTowardsScalar(src[i], target[i], maxDistanceDelta[i]);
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

internal sealed class SerialVector4Operation : ISpanVectorOperation<Vector4>
{
    public bool Supported => true;

    public void Dot(Span<Vector4> left, Span<Vector4> right, Span<Vector4> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            var dot = Vector4.Dot(left[i], right[i]);
            result[i] = new Vector4(dot, dot, dot, dot);
        }
    }

    public void Cross(Span<Vector4> left, Span<Vector4> right, Span<Vector4> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = CrossScalar(left[i], right[i]);
        }
    }

    public void Normalize(Span<Vector4> src, Span<Vector4> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector4.Normalize(src[i]);
        }
    }

    public void Length(Span<Vector4> src, Span<float> result)
    {
        LengthSquared(src, result);
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MathF.Sqrt(result[i]);
        }
    }

    public void LengthSquared(Span<Vector4> src, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = src[i].LengthSquared();
        }
    }

    public void Distance(Span<Vector4> left, Span<Vector4> right, Span<float> result)
    {
        DistanceSquared(left, right, result);
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MathF.Sqrt(result[i]);
        }
    }

    public void DistanceSquared(Span<Vector4> left, Span<Vector4> right, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector4.DistanceSquared(left[i], right[i]);
        }
    }

    public void Angle(Span<Vector4> left, Span<Vector4> right, Span<float> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            var l = left[i];
            var r = right[i];
            var denominator = l.Length() * r.Length();
            result[i] = denominator <= 0f ? 0f : MathF.Acos(Math.Clamp(Vector4.Dot(l, r) / denominator, -1f, 1f));
        }
    }

    public void Reflect(Span<Vector4> src, Span<Vector4> normal, Span<Vector4> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = ReflectScalar(src[i], normal[i]);
        }
    }

    public void Refract(Span<Vector4> src, Span<Vector4> normal, Vector4 eta, Span<Vector4> result)
    {
        var etaRatio = eta.X;
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = RefractScalar(src[i], normal[i], etaRatio);
        }
    }

    public void FaceForward(Span<Vector4> src, Span<Vector4> normal, Span<float> incident, Span<Vector4> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = incident[i] < 0f ? src[i] : -src[i];
        }
    }

    public void FaceForward(Span<Vector4> src, Span<Vector4> normal, Span<Vector4> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = Vector4.Dot(normal[i], src[i]) < 0f ? src[i] : -src[i];
        }
    }

    public void MoveTowards(Span<Vector4> src, Span<Vector4> target, Span<float> maxDistanceDelta, Span<Vector4> result)
    {
        for (var i = 0; i < result.Length; i++)
        {
            result[i] = MoveTowardsScalar(src[i], target[i], maxDistanceDelta[i]);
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