using Gubbins.Entities;

namespace Gubbins.Graphic.Tests;

/// <summary>
/// Reaches one segment of a column by walking to it, which is what a caller that has an index does.
/// </summary>
/// <remarks>
/// A column is walked rather than indexed, so these are here for the tests that name a segment rather than loop over
/// them. Nothing in the library indexes a column: a loop enumerates it.
/// </remarks>
internal static class SegmentAccess
{
    /// <summary>
    /// Gets the segment at an index, walking the ones before it.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="segments">The column.</param>
    /// <param name="index">The segment index.</param>
    /// <returns>The segment, or an empty span when there is no such segment.</returns>
    internal static Span<T> At<T>(this ChunkSegments<T> segments, int index) where T : unmanaged
    {
        var cursor = segments.From(index);

        return cursor.MoveNext() ? cursor.Current : default;
    }

    /// <summary>
    /// Gets the first segment.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="segments">The column.</param>
    /// <returns>The segment, or an empty span when the column is empty.</returns>
    internal static Span<T> First<T>(this ChunkSegments<T> segments) where T : unmanaged => segments.At(0);
}
