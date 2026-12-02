namespace Gubbins.Entities;

/// <summary>
/// A read-only view over the chunks that match a query.
/// </summary>
/// <remarks>
/// <para>
/// Obtained from <see cref="ChunkLayout.AsReadOnly"/>. It exposes the same query surface as <see cref="ChunkLayout"/> but hands
/// out read-only data — <see cref="ReadOnlyChunkSegments{T}"/> instead of <see cref="ChunkSegments{T}"/> — and never
/// marks a chunk as written, so reading cannot write component data and cannot make a chunk look written to another
/// system's <see cref="ChunkLayout.ChangedSince"/> filter.
/// </para>
/// <para>
/// The iteration methods share their names with the write-side ones (<c>ForEach</c>, <c>ForEachAsync</c>) because the
/// receiver type selects the access: an action taking <c>ref</c> components only binds to <see cref="ChunkLayout"/>, and one
/// taking <c>in</c> components only binds to this type. Overloading the same receiver on the delegate type instead
/// would be ambiguous, because a lambda declared with <c>in</c> parameters also converts to the <c>ref</c> delegate.
/// </para>
/// </remarks>
public partial struct ReadOnlyChunkLayout
{
    /// <summary>
    /// The write-side query this view reads through. It was created without write access, so every read through it
    /// leaves the change versions alone.
    /// </summary>
    private readonly ChunkLayout m_Chunks;

    /// <param name="chunks">A query created without write access.</param>
    internal ReadOnlyChunkLayout(ChunkLayout chunks) => m_Chunks = chunks;

    /// <summary>
    /// Gets the number of chunks in this collection.
    /// </summary>
    /// <remarks>
    /// ChunkLayout skipped by the view's filters are not counted.
    /// </remarks>
    public readonly int SegmentCount => m_Chunks.SegmentCount;

    /// <summary>
    /// Gets the number of elements across every segment, which costs one walk over the chunks.
    /// </summary>
    public readonly int ElementCount => m_Chunks.ElementCount;

    /// <summary>
    /// Returns a view that only iterates chunks written after <paramref name="version"/>.
    /// </summary>
    /// <param name="version">
    /// The version a chunk must be newer than, which is the position the caller captured before its previous pass: read
    /// <see cref="EntityRepository.Version"/> before filtering and keep that value in a field of the caller's own.
    /// </param>
    /// <remarks>
    /// A read-only pass only iterates the chunks something wrote since the captured version, so its work is
    /// proportional to what changed rather than to what exists.
    /// </remarks>
    public readonly ReadOnlyChunkLayout ChangedSince(long version) => new(m_Chunks.ChangedSince(version));

    /// <summary>
    /// Returns a view that also iterates disabled entities.
    /// </summary>
    /// <remarks>
    /// Queries skip archetypes carrying <see cref="Disabled"/> unless their filter includes it. Use this to read them
    /// anyway, for example to list them before enabling or deleting them.
    /// </remarks>
    public readonly ReadOnlyChunkLayout IncludeDisabled() => new(m_Chunks.IncludeDisabled());
}