namespace Gubbins.Entities;

/// <summary>
/// The counter a repository and its archetypes share, advanced whenever an archetype or a chunk appears.
/// </summary>
/// <remarks>
/// A cached query walked a set of archetypes at some value of this counter. Any later value means the set it walked may
/// have grown, so the query is rebuilt before it is used again. Nothing else invalidates a query: adding an entity to an
/// existing chunk does not change which chunks the query matches, and moving an entity between archetypes creates a
/// chunk in the one it arrives in.
/// </remarks>
internal sealed class StructureVersion
{
    /// <summary>
    /// Gets the current value, which is the number of times the structure has changed.
    /// </summary>
    internal int Value { get; private set; }

    /// <summary>
    /// Records that an archetype or a chunk appeared.
    /// </summary>
    internal void Advance() => Value++;
}
