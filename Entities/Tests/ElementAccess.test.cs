namespace Gubbins.Entities.Tests;

/// <summary>
/// Reaches one element of a component sequence by walking to it, which is what a caller that has an index does.
/// </summary>
/// <remarks>
/// A sequence is walked rather than indexed, so these are here for the tests that name an element rather than loop over
/// them. Nothing in the library indexes one: a loop enumerates it.
/// </remarks>
internal static class ElementAccess
{
    /// <summary>
    /// Gets the element at an index, walking the ones before it.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="elements">The sequence.</param>
    /// <param name="index">The element index.</param>
    /// <returns>The element.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the sequence is shorter than the index.</exception>
    internal static T At<T>(this ChunkLayout.SegmentElements<T> elements, int index) where T : unmanaged
    {
        var position = 0;

        foreach (ref var value in elements)
        {
            if (position++ == index)
            {
                return value;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>
    /// Gets the first element of a sequence.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="elements">The sequence.</param>
    /// <returns>The element.</returns>
    internal static T First<T>(this ChunkLayout.SegmentElements<T> elements) where T : unmanaged => elements.At(0);

    /// <summary>
    /// Gets the element at an index, walking the ones before it.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="elements">The sequence.</param>
    /// <param name="index">The element index.</param>
    /// <returns>The element.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when the sequence is shorter than the index.</exception>
    internal static T At<T>(this ReadOnlyChunkLayout.ReadOnlySegmentElements<T> elements, int index) where T : unmanaged
    {
        var position = 0;

        foreach (var value in elements)
        {
            if (position++ == index)
            {
                return value;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>
    /// Gets the first element of a read-only sequence.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="elements">The sequence.</param>
    /// <returns>The element.</returns>
    internal static T First<T>(this ReadOnlyChunkLayout.ReadOnlySegmentElements<T> elements) where T : unmanaged => elements.At(0);
}
