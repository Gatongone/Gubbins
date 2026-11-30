using System.Numerics;

namespace Gubbins.Span;

/// <summary>
/// The per element math of a unary number operation: one value and one operand in, one value out.
/// </summary>
/// <remarks>
/// A kernel is what the driver walks the range with. It supplies the scalar form always, and the vector form so the
/// driver can raise its lane width; a kernel that cannot be expressed as a vector instruction simply does not offer
/// one, and the driver stays scalar for it.
/// </remarks>
/// <typeparam name="T">The element type.</typeparam>
internal interface IUnaryKernel<T> where T : unmanaged
{
    /// <summary>
    /// Applies the operation to one element.
    /// </summary>
    /// <param name="value">The element.</param>
    /// <param name="operand">The operand the operation takes.</param>
    /// <returns>The result.</returns>
    T Apply(T value, T operand);

    /// <summary>
    /// Applies the operation to a whole vector at once.
    /// </summary>
    /// <param name="value">The elements.</param>
    /// <param name="operand">The operand, broadcast to every lane.</param>
    /// <returns>The result.</returns>
    Vector<T> Apply(Vector<T> value, Vector<T> operand);
}

/// <summary>
/// The per element math of a pair operation: two values in, one value out.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal interface IBinaryKernel<T> where T : unmanaged
{
    /// <summary>
    /// Applies the operation to one pair.
    /// </summary>
    /// <param name="left">The left operand.</param>
    /// <param name="right">The right operand.</param>
    /// <returns>The result.</returns>
    T Apply(T left, T right);

    /// <summary>
    /// Applies the operation to a whole vector of pairs at once.
    /// </summary>
    /// <param name="left">The left operands.</param>
    /// <param name="right">The right operands.</param>
    /// <returns>The result.</returns>
    Vector<T> Apply(Vector<T> left, Vector<T> right);
}

/// <summary>
/// Adds the operand to every element.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal readonly struct AddKernel<T> : IUnaryKernel<T> where T : unmanaged
{
    /// <inheritdoc/>
    public T Apply(T value, T operand) => Operations<T>.Add(value, operand);

    /// <inheritdoc/>
    public Vector<T> Apply(Vector<T> value, Vector<T> operand) => value + operand;
}

/// <summary>
/// Subtracts the operand from every element.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal readonly struct SubtractKernel<T> : IUnaryKernel<T> where T : unmanaged
{
    /// <inheritdoc/>
    public T Apply(T value, T operand) => Operations<T>.Subtract(value, operand);

    /// <inheritdoc/>
    public Vector<T> Apply(Vector<T> value, Vector<T> operand) => value - operand;
}

/// <summary>
/// Multiplies every element by the operand.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal readonly struct MultiplyKernel<T> : IUnaryKernel<T> where T : unmanaged
{
    /// <inheritdoc/>
    public T Apply(T value, T operand) => Operations<T>.Multiply(value, operand);

    /// <inheritdoc/>
    public Vector<T> Apply(Vector<T> value, Vector<T> operand) => value * operand;
}

/// <summary>
/// Divides every element by the operand.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal readonly struct DivideKernel<T> : IUnaryKernel<T> where T : unmanaged
{
    /// <inheritdoc/>
    public T Apply(T value, T operand) => Operations<T>.Divide(value, operand);

    /// <inheritdoc/>
    public Vector<T> Apply(Vector<T> value, Vector<T> operand) => value / operand;
}

/// <summary>
/// Replaces every element with its remainder modulo the operand.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal readonly struct ModuloKernel<T> : IUnaryKernel<T> where T : unmanaged
{
    /// <inheritdoc/>
    public T Apply(T value, T operand) => Operations<T>.Modulo(value, operand);

    /// <inheritdoc/>
    public Vector<T> Apply(Vector<T> value, Vector<T> operand) => VectorMath.Modulo(value, operand);
}

/// <summary>
/// Takes the larger of every pair.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal readonly struct MaxKernel<T> : IBinaryKernel<T> where T : unmanaged
{
    /// <inheritdoc/>
    public T Apply(T left, T right) => Operations<T>.GreaterThan(left, right) ? left : right;

    /// <inheritdoc/>
    public Vector<T> Apply(Vector<T> left, Vector<T> right) => Vector.Max(left, right);
}

/// <summary>
/// Takes the smaller of every pair.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
internal readonly struct MinKernel<T> : IBinaryKernel<T> where T : unmanaged
{
    /// <inheritdoc/>
    public T Apply(T left, T right) => Operations<T>.LessThan(left, right) ? left : right;

    /// <inheritdoc/>
    public Vector<T> Apply(Vector<T> left, Vector<T> right) => Vector.Min(left, right);
}
