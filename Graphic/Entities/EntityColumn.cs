using Gubbins.Unsafe;

namespace Gubbins.Graphic.Entities;

/// <summary>
/// One component column of a chunk, as a dispatch binds it: the elements the device reads or writes where the chunk
/// already holds them.
/// </summary>
/// <remarks>
/// <para>
/// A column is the address the elements start at and the number of bytes they take, without the type they are made of,
/// which is what lets a kernel that declares any number of columns be dispatched through one call instead of one call per
/// shape.
/// </para>
/// <para>
/// The bytes belong to the chunk: this value borrows them, and the pass adopts the block for the length of the dispatch
/// and lets it go again, so nothing here owns anything.
/// </para>
/// </remarks>
public readonly struct EntityColumn
{
    private readonly nint m_Address;
    private readonly nuint m_Bytes;
    private readonly int m_Length;

    private EntityColumn(nint address, nuint bytes, int length)
    {
        m_Address = address;
        m_Bytes = bytes;
        m_Length = length;
    }

    /// <summary>
    /// Gets the number of elements in the column.
    /// </summary>
    public int Length => m_Length;

    /// <summary>
    /// Gets the address of the first element.
    /// </summary>
    internal nint Address => m_Address;

    /// <summary>
    /// Gets the number of bytes the column holds.
    /// </summary>
    internal nuint Bytes => m_Bytes;

    /// <summary>
    /// Reads a column of a chunk, which the chunk has to keep alive until the dispatch it is passed to has been recorded.
    /// </summary>
    /// <typeparam name="T">The element type, which is an unmanaged value.</typeparam>
    /// <param name="column">The elements.</param>
    /// <returns>The column.</returns>
    public static unsafe EntityColumn From<T>(Span<T> column) where T : unmanaged
        => new((nint)Native.GetFirstElementAddress(column), (nuint)((long)column.Length * sizeof(T)), column.Length);
}
