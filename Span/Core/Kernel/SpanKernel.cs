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
/// A range long enough to be worth a split is handed to <see cref="ParallelRange"/>, and each worker runs the same
/// loop over its slice. The slices cross a thread boundary as addresses, because a span cannot: the range is pinned
/// for the length of the call and each worker makes its own span from the address it was given.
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
    internal static unsafe void Map<T, TKernel>(Span<T> source, T operand, Span<T> destination, SpanExecution execution)
        where T : unmanaged
        where TKernel : struct, IUnaryKernel<T>
    {
        RequireDestination(source, destination);

        var length = source.Length;
        var workers = Workers<T>(length, execution, 2);

        if (workers > 1)
        {
            fixed (T* sourcePointer = source)
            fixed (T* destinationPointer = destination)
            {
                ParallelRange.For(
                    length,
                    workers,
                    new UnaryChunk<T>(sourcePointer, destinationPointer, operand),
                    static (start, count, state) => MapRange<T, TKernel>(
                        new Span<T>(state.Source + start, count),
                        state.Operand,
                        new Span<T>(state.Destination + start, count),
                        SpanExecution.Simd));

                return;
            }
        }

        MapRange<T, TKernel>(source, operand, destination, execution);
    }

    /// <summary>
    /// Applies a unary kernel over one range, on the calling thread.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <typeparam name="TKernel">The kernel that supplies the arithmetic.</typeparam>
    /// <param name="source">The elements to read.</param>
    /// <param name="operand">The operand the kernel takes.</param>
    /// <param name="destination">Where the results are written.</param>
    /// <param name="execution">How wide to step.</param>
    private static void MapRange<T, TKernel>(Span<T> source, T operand, Span<T> destination, SpanExecution execution)
        where T : unmanaged
        where TKernel : struct, IUnaryKernel<T>
    {
        var kernel = default(TKernel);
        var index = 0;

        if (execution.UseVector && SpanVectors.Accelerated)
        {
            var width = SimdVector<T>.Size;
            var end = source.Length - width;
            var broadcast = new Vector<T>(operand);

            for (; index <= end; index += width)
            {
                SimdVector<T>.Store(kernel.Apply(SimdVector<T>.Load(source, index), broadcast), destination, index);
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

        if (execution.UseVector && SpanVectors.Accelerated)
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
    internal static unsafe void MapPair<T, TKernel>(Span<T> left, Span<T> right, Span<T> destination, SpanExecution execution)
        where T : unmanaged
        where TKernel : struct, IBinaryKernel<T>
    {
        RequireSameLength(left, right);
        RequireDestination(left, destination);

        var length = left.Length;
        var workers = Workers<T>(length, execution, 3);

        if (workers > 1)
        {
            fixed (T* leftPointer = left)
            fixed (T* rightPointer = right)
            fixed (T* destinationPointer = destination)
            {
                ParallelRange.For(
                    length,
                    workers,
                    new PairChunk<T>(leftPointer, rightPointer, destinationPointer),
                    static (start, count, state) => MapPairRange<T, TKernel>(
                        new Span<T>(state.Left + start, count),
                        new Span<T>(state.Right + start, count),
                        new Span<T>(state.Destination + start, count),
                        SpanExecution.Simd));

                return;
            }
        }

        MapPairRange<T, TKernel>(left, right, destination, execution);
    }

    /// <summary>
    /// Applies a pair kernel over one range, on the calling thread.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <typeparam name="TKernel">The kernel that supplies the arithmetic.</typeparam>
    /// <param name="left">The left operands.</param>
    /// <param name="right">The right operands.</param>
    /// <param name="destination">Where the results are written.</param>
    /// <param name="execution">How wide to step.</param>
    private static void MapPairRange<T, TKernel>(Span<T> left, Span<T> right, Span<T> destination, SpanExecution execution)
        where T : unmanaged
        where TKernel : struct, IBinaryKernel<T>
    {
        var kernel = default(TKernel);
        var index = 0;

        if (execution.UseVector && SpanVectors.Accelerated)
        {
            var width = SimdVector<T>.Size;
            var end = left.Length - width;

            for (; index <= end; index += width)
            {
                SimdVector<T>.Store(
                    kernel.Apply(SimdVector<T>.Load(left, index), SimdVector<T>.Load(right, index)),
                    destination,
                    index);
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

    /// <summary>
    /// The number of workers a range earns: one unless the range is long enough to be worth splitting, and never
    /// more than the working set or the physical cores support.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="length">The elements to run over.</param>
    /// <param name="execution">How wide to step; a range pinned to the serial lowering is never split.</param>
    /// <param name="columns">How many spans the pass reads and writes, which is what its working set is.</param>
    private static unsafe int Workers<T>(int length, SpanExecution execution, int columns) where T : unmanaged
        => execution.UseVector && length >= ParallelRange.CHUNKING_THRESHOLD
            ? ParallelRange.WorkersForBytes((long)length * columns * sizeof(T))
            : 1;

    /// <summary>
    /// One slice of a unary pass, held as addresses because a span cannot cross a thread boundary.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    private readonly unsafe struct UnaryChunk<T>(T* source, T* destination, T operand) where T : unmanaged
    {
        public readonly T* Source      = source;
        public readonly T* Destination = destination;
        public readonly T  Operand     = operand;
    }

    /// <summary>
    /// One slice of a pair pass, held as addresses because a span cannot cross a thread boundary.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    private readonly unsafe struct PairChunk<T>(T* left, T* right, T* destination) where T : unmanaged
    {
        public readonly T* Left        = left;
        public readonly T* Right       = right;
        public readonly T* Destination = destination;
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
