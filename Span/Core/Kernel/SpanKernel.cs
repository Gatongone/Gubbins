using System.Numerics;

namespace Gubbins.Span;

/// <summary>
/// Walks a range and applies a kernel to it: one loop, parameterised by how wide it steps.
/// </summary>
/// <remarks>
/// <para>
/// This is the one implementation the operation classes used to spell out separately. Each of them now names a
/// kernel and a step width instead of carrying its own loop, so the arithmetic exists once.
/// </para>
/// <para>
/// Everything here stays scalar until a kernel offers a vector form and the hardware accelerates it: a missing
/// vector form is not a fallback, it is a narrower lane width, and the same loop handles both.
/// </para>
/// <para>
/// The type walks the range it is handed on the calling thread. A caller that owns a whole range and wants it split
/// does that with <see cref="ParallelRange"/> and calls the operation on each slice, which is why no operation here
/// knows about workers.
/// </para>
/// </remarks>
internal static class SpanKernel
{
    /// <summary>
    /// Applies a unary kernel to every element.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <typeparam name="TKernel">The kernel that supplies the arithmetic.</typeparam>
    /// <param name="source">The elements to read.</param>
    /// <param name="operand">The operand the kernel takes.</param>
    /// <param name="destination">Where the results are written; at least as long as <paramref name="source"/>.</param>
    /// <param name="execution">How wide to step.</param>
    internal static void Map<T, TKernel>(Span<T> source, T operand, Span<T> destination, SpanExecution execution)
        where T : unmanaged
        where TKernel : struct, IUnaryKernel<T>
    {
        RequireDestination(source, destination);

        var kernel = default(TKernel);
        var index = 0;

        if (execution.UseVector && Vector.IsHardwareAccelerated)
        {
            var width = Vector<T>.Count;
            var end = source.Length - source.Length % width;
            var broadcast = new Vector<T>(operand);

            for (; index < end; index += width)
            {
                var value = new Vector<T>(source.Slice(index, width));
                kernel.Apply(value, broadcast).CopyTo(destination.Slice(index, width));
            }
        }

        for (; index < source.Length; index++)
        {
            destination[index] = kernel.Apply(source[index], operand);
        }
    }

    /// <summary>
    /// Applies a unary kernel to the elements the mask selects, leaving every other destination element untouched.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <typeparam name="TKernel">The kernel that supplies the arithmetic.</typeparam>
    /// <param name="source">The elements to read.</param>
    /// <param name="operand">The operand the kernel takes.</param>
    /// <param name="destination">Where the results are written.</param>
    /// <param name="mask">One selector per element.</param>
    /// <param name="execution">How wide to step.</param>
    internal static void MapMasked<T, TKernel>(Span<T> source, T operand, Span<T> destination, ReadOnlySpan<bool> mask, SpanExecution execution)
        where T : unmanaged
        where TKernel : struct, IUnaryKernel<T>
    {
        Operations<T>.ValidateMaskedOperand(source, destination, mask);

        var kernel = default(TKernel);
        var index = 0;

        if (execution.UseVector && Vector.IsHardwareAccelerated)
        {
            var width = Vector<T>.Count;
            var end = source.Length - source.Length % width;
            var broadcast = new Vector<T>(operand);
            Span<T> buffer = stackalloc T[width];

            for (; index < end; index += width)
            {
                var value = new Vector<T>(source.Slice(index, width));
                kernel.Apply(value, broadcast).CopyTo(buffer);

                for (var lane = 0; lane < width; lane++)
                {
                    if (mask[index + lane])
                    {
                        destination[index + lane] = buffer[lane];
                    }
                }
            }
        }

        for (; index < source.Length; index++)
        {
            if (mask[index])
            {
                destination[index] = kernel.Apply(source[index], operand);
            }
        }
    }

    /// <summary>
    /// Applies a pair kernel element by element.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <typeparam name="TKernel">The kernel that supplies the arithmetic.</typeparam>
    /// <param name="left">The left operands.</param>
    /// <param name="right">The right operands; the same length as <paramref name="left"/>.</param>
    /// <param name="destination">Where the results are written; at least as long as <paramref name="left"/>.</param>
    /// <param name="execution">How wide to step.</param>
    internal static void MapPair<T, TKernel>(Span<T> left, Span<T> right, Span<T> destination, SpanExecution execution)
        where T : unmanaged
        where TKernel : struct, IBinaryKernel<T>
    {
        RequireSameLength(left, right);
        RequireDestination(left, destination);

        var kernel = default(TKernel);
        var index = 0;

        if (execution.UseVector && Vector.IsHardwareAccelerated)
        {
            var width = Vector<T>.Count;
            var end = left.Length - left.Length % width;

            for (; index < end; index += width)
            {
                var l = new Vector<T>(left.Slice(index, width));
                var r = new Vector<T>(right.Slice(index, width));
                kernel.Apply(l, r).CopyTo(destination.Slice(index, width));
            }
        }

        for (; index < left.Length; index++)
        {
            destination[index] = kernel.Apply(left[index], right[index]);
        }
    }

    /// <summary>
    /// Applies a pair kernel to the elements the mask selects, leaving every other destination element untouched.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <typeparam name="TKernel">The kernel that supplies the arithmetic.</typeparam>
    /// <param name="left">The left operands.</param>
    /// <param name="right">The right operands.</param>
    /// <param name="destination">Where the results are written.</param>
    /// <param name="mask">One selector per element.</param>
    /// <param name="execution">How wide to step. The masked pair path stays scalar, because a sparse write is
    /// cheaper than materialising a vector and blending it back.</param>
    internal static void MapPairMasked<T, TKernel>(Span<T> left, Span<T> right, Span<T> destination, ReadOnlySpan<bool> mask, SpanExecution execution)
        where T : unmanaged
        where TKernel : struct, IBinaryKernel<T>
    {
        Operations<T>.ValidateMaskedPair(left, right, destination, mask);

        var kernel = default(TKernel);

        for (var index = 0; index < left.Length; index++)
        {
            if (mask[index])
            {
                destination[index] = kernel.Apply(left[index], right[index]);
            }
        }
    }

    private static void RequireDestination<T>(ReadOnlySpan<T> source, ReadOnlySpan<T> destination) where T : unmanaged
    {
        if (destination.Length < source.Length)
        {
            throw new ArgumentException("The result span must be at least as long as the source span.", nameof(destination));
        }
    }

    private static void RequireSameLength<T>(ReadOnlySpan<T> left, ReadOnlySpan<T> right) where T : unmanaged
    {
        if (left.Length != right.Length)
        {
            throw new ArgumentException("Left and right spans must have the same length.", nameof(right));
        }
    }
}
