namespace Gubbins.Entities;

/// <summary>
/// The storage location of an entity and the version of its current incarnation, one entry per entity index.
/// </summary>
/// <remarks>
/// <para>
/// The handle itself lives in the entity column of the chunk the entity occupies, so this record only carries what the
/// repository cannot derive from that column: which chunk the entity is in, where in the chunk it sits, and the version
/// the slot has reached.
/// </para>
/// <para>
/// The version has to outlive the row: a removal frees the row and the next insert may overwrite it, so the next
/// incarnation's version is kept here and only ever increases. That is what keeps a stale handle from matching a
/// reused slot.
/// </para>
/// </remarks>
internal struct EntityRecord
{
    /// <summary>
    /// The chunk where the entity's component data is stored.
    /// </summary>
    public Chunk Chunk;

    /// <summary>
    /// The zero-based index position of the entity within the chunk's internal storage arrays.
    /// </summary>
    public int IndexInChunk;

    /// <summary>
    /// The version of the entity the slot currently holds, which only increases as the slot is reused.
    /// </summary>
    public uint Version;
}