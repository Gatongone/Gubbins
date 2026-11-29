namespace Gubbins.Span;

public interface ISpanOperation<T>
{
    /// <summary>
    /// Whether the span operation supported.
    /// </summary>
    bool Supported { get; }
}

#region Comparison

public interface ISpanEquals<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Whether both spans have the same length and every same-index element pair is equal.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    bool EqualsAll(ReadOnlySpan<T> left, ReadOnlySpan<T> right);

    /// <summary>
    /// Whether any same-index element pair is equal. Only the overlapping prefix is inspected, so spans of
    /// different lengths are compared up to the shorter one.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    bool EqualsAny(ReadOnlySpan<T> left, ReadOnlySpan<T> right);

    /// <summary>
    /// Writes <see langword="true"/> for every same-index element pair that is equal.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">One mask lane per comparison.</param>
    void Equals(Span<T> left, Span<T> right, Span<bool> result);

    /// <summary>
    /// Writes <see langword="true"/> for every same-index element pair that is not equal.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">One mask lane per comparison.</param>
    void NotEquals(Span<T> left, Span<T> right, Span<bool> result);
}

public interface ISpanCompare<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Lexicographic sequence comparison: a negative value when <paramref name="left"/> sorts before
    /// <paramref name="right"/>, a positive value when it sorts after, and zero when both spans are equal,
    /// lengths included.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    int Compare(ReadOnlySpan<T> left, ReadOnlySpan<T> right);

    /// <summary>
    /// Writes -1, 0 or 1 for every same-index element pair.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">One element per comparison.</param>
    void Compare(Span<T> left, Span<T> right, Span<int> result);

    /// <summary>
    /// Writes <see langword="true"/> where the left element is greater than the right element.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">One mask lane per comparison.</param>
    void GreaterThan(Span<T> left, Span<T> right, Span<bool> result);

    /// <summary>
    /// Writes <see langword="true"/> where the left element is greater than or equal to the right element.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">One mask lane per comparison.</param>
    void GreaterThanOrEquals(Span<T> left, Span<T> right, Span<bool> result);

    /// <summary>
    /// Writes <see langword="true"/> where the left element is less than the right element.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">One mask lane per comparison.</param>
    void LessThan(Span<T> left, Span<T> right, Span<bool> result);

    /// <summary>
    /// Writes <see langword="true"/> where the left element is less than or equal to the right element.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">One mask lane per comparison.</param>
    void LessThanOrEquals(Span<T> left, Span<T> right, Span<bool> result);
}

#endregion

#region Number

public interface ISpanAddition<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply addition operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result.</param>
    void Add(Span<T> src, T operand, Span<T> result);

    /// <summary>
    /// Adds <paramref name="operand"/> to the elements selected by <paramref name="mask"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="src">Source span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element; the same length as <paramref name="src"/>.</param>
    void AddMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask);
}

public interface ISpanSubtraction<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply subtraction operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result.</param>
    void Subtract(Span<T> src, T operand, Span<T> result);

    /// <summary>
    /// Subtracts <paramref name="operand"/> from the elements selected by <paramref name="mask"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="src">Source span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element; the same length as <paramref name="src"/>.</param>
    void SubtractMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask);
}

public interface ISpanMultiply<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply multiply operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result.</param>
    void Multiply(Span<T> src, T operand, Span<T> result);

    /// <summary>
    /// Multiplies the elements selected by <paramref name="mask"/> by <paramref name="operand"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="src">Source span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element; the same length as <paramref name="src"/>.</param>
    void MultiplyMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask);
}

public interface ISpanDivision<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply division operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result.</param>
    void Divide(Span<T> src, T operand, Span<T> result);

    /// <summary>
    /// Divides the elements selected by <paramref name="mask"/> by <paramref name="operand"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="src">Source span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element; the same length as <paramref name="src"/>.</param>
    void DivideMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask);
}

public interface ISpanModulus<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply modulo operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result.</param>
    void Modulo(Span<T> src, T operand, Span<T> result);

    /// <summary>
    /// Replaces the elements selected by <paramref name="mask"/> with their remainder modulo <paramref name="operand"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="src">Source span.</param>
    /// <param name="operand">Object of the operation.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element; the same length as <paramref name="src"/>.</param>
    void ModuloMasked(Span<T> src, T operand, Span<T> result, ReadOnlySpan<bool> mask);
}

public interface ISpanSqrt<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply square root operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Sqrt(Span<T> src, Span<T> result);
}

public interface ISpanMax<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply max operation to the span.
    /// </summary>
    /// <param name="left">Span that has the same length with <c>right</c>.</param>
    /// <param name="right">Span that has the same length with <c>left</c>.</param>
    /// <param name="result">Result.</param>
    void Max(Span<T> left, Span<T> right, Span<T> result);

    /// <summary>
    /// Takes the larger of the two elements where <paramref name="mask"/> is <see langword="true"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element.</param>
    void MaxMasked(Span<T> left, Span<T> right, Span<T> result, ReadOnlySpan<bool> mask);

    /// <summary>
    /// Get a max element from the span.
    /// </summary>
    /// <param name="src">Span.</param>
    T GetMax(Span<T> src);
}

public interface ISpanMin<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply min operation to the span.
    /// </summary>
    /// <param name="left">Span that has the same length with <c>right</c>.</param>
    /// <param name="right">Span that has the same length with <c>left</c>.</param>
    /// <param name="result">Result.</param>
    void Min(Span<T> left, Span<T> right, Span<T> result);

    /// <summary>
    /// Takes the smaller of the two elements where <paramref name="mask"/> is <see langword="true"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="left">Left operand.</param>
    /// <param name="right">Right operand.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element.</param>
    void MinMasked(Span<T> left, Span<T> right, Span<T> result, ReadOnlySpan<bool> mask);

    /// <summary>
    /// Get a min element from the span.
    /// </summary>
    /// <param name="src">Span.</param>
    T GetMin(Span<T> src);
}

public interface ISpanNumberOperation<T> : ISpanAddition<T>, ISpanSubtraction<T>, ISpanMultiply<T>, ISpanDivision<T>, ISpanModulus<T>, ISpanMax<T>, ISpanMin<T> where T : struct;

#endregion

# region Real

public interface ISpanFloor<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply floor operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Floor(Span<T> src, Span<T> result);
}

public interface ISpanCeiling<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply ceiling operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Ceiling(Span<T> src, Span<T> result);
}

public interface ISpanClamp<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply Clamp operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="min">Min value.</param>
    /// <param name="max">Max value.</param>
    /// <param name="result">Result.</param>
    void Clamp(Span<T> src, Span<T> min, Span<T> max, Span<T> result);

    /// <summary>
    /// Apply Clamp operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="min">Min value.</param>
    /// <param name="max">Max value.</param>
    /// <param name="result">Result.</param>
    void Clamp(Span<T> src, T min, T max, Span<T> result);
}

public interface ISpanLerp<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply Lerp operation to the span.
    /// </summary>
    /// <param name="x">Span x.</param>
    /// <param name="y">Span y.</param>
    /// <param name="amount">A value between 0 and 1 that indicates the weight of <c>y</c>.</param>
    /// <param name="result">Result.</param>
    void Lerp(Span<T> x, Span<T> y, Span<T> amount, Span<T> result);

    /// <summary>
    /// Apply Lerp operation to the span.
    /// </summary>
    /// <param name="x">Span x.</param>
    /// <param name="y">Span y.</param>
    /// <param name="amount">A value between 0 and 1 that indicates the weight of <c>y</c>.</param>
    /// <param name="result">Result.</param>
    void Lerp(Span<T> x, T y, Span<T> amount, Span<T> result);
}

public interface ISpanHypot<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply Hypot operation to the span.
    /// </summary>
    /// <param name="x">Span x.</param>
    /// <param name="y">Span y.</param>
    /// <param name="result">Result.</param>
    void Hypot(Span<T> x, Span<T> y, Span<T> result);

    /// <summary>
    /// Apply Hypot operation to the span.
    /// </summary>
    /// <param name="x">Span x.</param>
    /// <param name="y">Span y.</param>
    /// <param name="result">Result.</param>
    void Hypot(Span<T> x, T y, Span<T> result);
}

public interface ISpanExp<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply exp operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Exp(Span<T> src, Span<T> result);
}

public interface ISpanLog<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply log operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Log(Span<T> src, Span<T> result);
}

public interface ISpanRound<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply round operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Round(Span<T> src, Span<T> result);
}

public interface ISpanTruncate<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply truncate operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Truncate(Span<T> src, Span<T> result);
}

public interface ISpanPow<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply pow operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="exponent">Exponent.</param>
    /// <param name="result">Result.</param>
    void Pow(Span<T> src, T exponent, Span<T> result);

    /// <summary>
    /// Apply pow operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="exponent">Exponent.</param>
    /// <param name="result">Result.</param>
    void Pow(Span<T> src, Span<T> exponent, Span<T> result);
}

public interface ISpanTrigonometric<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply sin operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Sin(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply cos operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Cos(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply tan operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Tan(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply sinh operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Sinh(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply cosh operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Cosh(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply tanh operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Tanh(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply asin operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Asin(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply acos operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Acos(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply atan operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Atan(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply asinh operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Asinh(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply acosh operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Acosh(Span<T> src, Span<T> result);

    /// <summary>
    /// Apply atanh operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Atanh(Span<T> src, Span<T> result);
}

public interface ISpanRealOperation<T> : ISpanSqrt<T>, ISpanClamp<T>, ISpanRound<T>, ISpanLerp<T>, ISpanHypot<T>, ISpanExp<T>, ISpanLog<T>, ISpanPow<T>, ISpanFloor<T>, ISpanCeiling<T>, ISpanTruncate<T>, ISpanTrigonometric<T> where T : struct;

#endregion

#region Vector

public interface ISpanDot<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply dot operation to the span.
    /// </summary>
    /// <param name="left">Span that has the same length with <c>right</c>.</param>
    /// <param name="right">Span that has the same length with <c>left</c>.</param>
    /// <param name="result">Result.</param>
    /// <returns>Result.</returns>
    void Dot(Span<T> left, Span<T> right, Span<T> result);
}

public interface ISpanCross<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply cross operation to the span.
    /// </summary>
    /// <param name="left">Span that has the same length with <c>right</c>.</param>
    /// <param name="right">Span that has the same length with <c>left</c>.</param>
    /// <param name="result">Result.</param>
    void Cross(Span<T> left, Span<T> right, Span<T> result);
}

public interface ISpanNormalize<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply normalize operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Normalize(Span<T> src, Span<T> result);
}

public interface ISpanLength<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply length operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void Length(Span<T> src, Span<float> result);

    /// <summary>
    /// Apply length squared operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="result">Result.</param>
    void LengthSquared(Span<T> src, Span<float> result);
}

public interface ISpanDistance<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply distance operation to the span.
    /// </summary>
    /// <param name="left">Span that has the same length with <c>right</c>.</param>
    /// <param name="right">Span that has the same length with <c>left</c>.</param>
    /// <param name="result">Result.</param>
    void Distance(Span<T> left, Span<T> right, Span<float> result);

    /// <summary>
    /// Apply distance squared operation to the span.
    /// </summary>
    /// <param name="left">Span that has the same length with <c>right</c>.</param>
    /// <param name="right">Span that has the same length with <c>left</c>.</param>
    /// <param name="result">Result.</param>
    void DistanceSquared(Span<T> left, Span<T> right, Span<float> result);
}

public interface ISpanAngle<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply angle operation to the span.
    /// </summary>
    /// <param name="left">Span that has the same length with <c>right</c>.</param>
    /// <param name="right">Span that has the same length with <c>left</c>.</param>
    /// <param name="result">Result.</param>
    void Angle(Span<T> left, Span<T> right, Span<float> result);
}

public interface ISpanReflect<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply reflect operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="normal">Normal.</param>
    /// <param name="result">Result.</param>
    void Reflect(Span<T> src, Span<T> normal, Span<T> result);
}

public interface ISpanRefract<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply refract operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="normal">Normal.</param>
    /// <param name="eta">Eta.</param>
    /// <param name="result">Result.</param>
    void Refract(Span<T> src, Span<T> normal, T eta, Span<T> result);
}

public interface ISpanFaceForward<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply face forward operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="normal">Normal.</param>
    /// <param name="incident">Incident.</param>
    /// <param name="result">Result.</param>
    void FaceForward(Span<T> src, Span<T> normal, Span<float> incident, Span<T> result);

    /// <summary>
    /// Apply face forward operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="normal">Normal.</param>
    /// <param name="result">Result.</param>
    void FaceForward(Span<T> src, Span<T> normal, Span<T> result);
}

public interface ISpanMoveTowards<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply move towards operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="target">Target.</param>
    /// <param name="maxDistanceDelta">Max distance delta.</param>
    /// <param name="result">Result.</param>
    void MoveTowards(Span<T> src, Span<T> target, Span<float> maxDistanceDelta, Span<T> result);
}

public interface ISpanVectorOperation<T> : ISpanDot<T>, ISpanCross<T>, ISpanNormalize<T>, ISpanLength<T>, ISpanDistance<T>, ISpanAngle<T>, ISpanReflect<T>, ISpanRefract<T>, ISpanFaceForward<T>, ISpanMoveTowards<T> where T : struct;

#endregion

#region Shift

public interface ISpanShiftLeft<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply shift left operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="count">Shift length.</param>
    /// <param name="result">Result.</param>
    void ShiftLeft(Span<T> src, int count, Span<T> result);

    /// <summary>
    /// Applies the left shift to the elements selected by <paramref name="mask"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="src">Source span.</param>
    /// <param name="count">Shift length.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element; the same length as <paramref name="src"/>.</param>
    void ShiftLeftMasked(Span<T> src, int count, Span<T> result, ReadOnlySpan<bool> mask);
}

public interface ISpanShiftRight<T> : ISpanOperation<T> where T : struct
{
    /// <summary>
    /// Apply shift right operation to the span.
    /// </summary>
    /// <param name="src">Span.</param>
    /// <param name="count">Shift length.</param>
    /// <param name="result">Result.</param>
    void ShiftRight(Span<T> src, int count, Span<T> result);

    /// <summary>
    /// Applies the right shift to the elements selected by <paramref name="mask"/>.
    /// Lanes whose mask element is <see langword="false"/> leave <paramref name="result"/> untouched.
    /// </summary>
    /// <param name="src">Source span.</param>
    /// <param name="count">Shift length.</param>
    /// <param name="result">Result; false lanes keep whatever the caller stored there.</param>
    /// <param name="mask">One selector per element; the same length as <paramref name="src"/>.</param>
    void ShiftRightMasked(Span<T> src, int count, Span<T> result, ReadOnlySpan<bool> mask);
}

public interface ISpanShift<T> : ISpanShiftLeft<T>, ISpanShiftRight<T> where T : struct;

#endregion
