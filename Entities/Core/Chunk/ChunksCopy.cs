using System;
using Gubbins.Span;

namespace Gubbins.Entities;

/// <summary>
/// Bulk copies between a component column and a contiguous buffer, one <see cref="Span{T}.CopyTo(Span{T})"/> per chunk.
/// </summary>
/// <remarks>
/// <para>
/// The per-chunk copy is already a memcpy; these helpers exist so the boilerplate offset arithmetic (and the two ways
/// to get it subtly wrong: the destination too short, or segments and elements counted differently) lives in one place.
/// The array overloads can also spread the copy over the worker pool, which is the only case where the copy itself gets
/// faster.
/// </para>
/// <para>
/// <see cref="Span{T}"/> cannot cross a worker boundary (it is a ref struct), so the parallel overloads take an array.
/// </para>
/// </remarks>
public static class ChunkSegmentsCopyExtensions
{
    /// <summary>
    /// Copies every component of <paramref name="components"/> into <paramref name="destination"/>, chunk by chunk.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="components">The component column to read.</param>
    /// <param name="destination">
    /// The buffer to fill; it must be at least as long as <see cref="ChunkSegments{T}.ElementCount"/>.
    /// </param>
    /// <exception cref="ArgumentException">The destination is shorter than the component count.</exception>
    public static void CopyTo<T>(this ChunkSegments<T> components, Span<T> destination) where T : unmanaged
    {
        var segments = components;
        var count = components.ElementCount;
        if (destination.Length < count)
        {
            throw new ArgumentException($"Destination holds {destination.Length} elements but the column holds {count}.", nameof(destination));
        }

        var offset = 0;
        foreach (var segment in segments)
        {
            segment.CopyTo(destination.Slice(offset, segment.Length));
            offset += segment.Length;
        }
    }

    /// <summary>
    /// Copies <paramref name="source"/> into every component of <paramref name="components"/>, chunk by chunk.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="components">The component column to write.</param>
    /// <param name="source">The buffer to read; it must be at least as long as <see cref="ChunkSegments{T}.ElementCount"/>.</param>
    /// <exception cref="ArgumentException">The source is shorter than the component count.</exception>
    public static void CopyFrom<T>(this ChunkSegments<T> components, ReadOnlySpan<T> source) where T : unmanaged
    {
        var segments = components;
        var count = components.ElementCount;
        if (source.Length < count)
        {
            throw new ArgumentException($"Source holds {source.Length} elements but the column holds {count}.", nameof(source));
        }

        var offset = 0;
        foreach (var segment in segments)
        {
            source.Slice(offset, segment.Length).CopyTo(segment);
            offset += segment.Length;
        }
    }

    /// <summary>
    /// Copies every component of <paramref name="components"/> into <paramref name="destination"/>, optionally
    /// spreading the per-chunk copies over the worker pool.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="components">The component column to read.</param>
    /// <param name="destination">The buffer to fill.</param>
    /// <param name="workerCount">
    /// The number of workers to use, or <c>0</c> to copy on the calling thread. Unlike <see cref="Span{T}"/>, an array
    /// can cross a worker boundary, which is what makes the parallel overload possible.
    /// </param>
    /// <exception cref="ArgumentException">The destination is shorter than the component count.</exception>
    public static void CopyTo<T>(this ChunkSegments<T> components, T[] destination, int workerCount = 0) where T : unmanaged
    {
        if (workerCount <= 0)
        {
            components.CopyTo(destination.AsSpan());
            return;
        }

        var segments = components;
        var count = components.ElementCount;
        if (destination.Length < count)
        {
            throw new ArgumentException($"Destination holds {destination.Length} elements but the column holds {count}.", nameof(destination));
        }

        var state = new CopyState<T>(segments, destination, true);
        ParallelRange.For(segments.Count, workerCount, state, static (start, length, s) => s.Run(start, length));
    }

    /// <summary>
    /// Copies <paramref name="source"/> into every component of <paramref name="components"/>, optionally spreading the
    /// per-chunk copies over the worker pool.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="components">The component column to write.</param>
    /// <param name="source">The buffer to read.</param>
    /// <param name="workerCount">The number of workers to use, or <c>0</c> to copy on the calling thread.</param>
    /// <exception cref="ArgumentException">The source is shorter than the component count.</exception>
    public static void CopyFrom<T>(this ChunkSegments<T> components, T[] source, int workerCount = 0) where T : unmanaged
    {
        if (workerCount <= 0)
        {
            components.CopyFrom(source.AsSpan());
            return;
        }

        var segments = components;
        var count = components.ElementCount;
        if (source.Length < count)
        {
            throw new ArgumentException($"Source holds {source.Length} elements but the column holds {count}.", nameof(source));
        }

        var state = new CopyState<T>(segments, source, false);
        ParallelRange.For(segments.Count, workerCount, state, static (start, length, s) => s.Run(start, length));
    }

    /// <summary>
    /// The state a copy worker needs; arrays, not spans, so it can cross the worker boundary.
    /// </summary>
    private sealed class CopyState<T>(ChunkSegments<T> segments, T[] buffer, bool toBuffer)
        where T : unmanaged
    {
        /// <summary>
        /// Copies the segments in <c>[start, start + length)</c>.
        /// </summary>
        public void Run(int start, int length)
        {
            // Each worker starts by summing the lengths it skips; that is O(segments) per worker in total, and it
            // avoids allocating a prefix-sum array on every copy. The cursor then starts on the segment it owns.
            var offset = 0;
            var head = segments.GetEnumerator();

            for (var i = 0; i < start && head.MoveNext(); i++)
            {
                offset += head.Current.Length;
            }

            var cursor = segments.From(start);

            for (var i = 0; i < length && cursor.MoveNext(); i++)
            {
                var segment = cursor.Current;

                if (toBuffer)
                {
                    segment.CopyTo(buffer.AsSpan(offset));
                }
                else
                {
                    buffer.AsSpan(offset, segment.Length).CopyTo(segment);
                }

                offset += segment.Length;
            }
        }
    }
}