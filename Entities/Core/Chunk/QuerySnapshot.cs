namespace Gubbins.Entities;

/// <summary>
/// The archetypes one filter matched at one value of the repository's structure counter, with the chunk count before
/// each of them.
/// </summary>
/// <remarks>
/// <para>
/// A snapshot never changes: a query that matches more archetypes later is a new snapshot, and a layout made before that
/// keeps the one it was made from. That is what lets a layout hold its own count instead of asking the repository again
/// on every access.
/// </para>
/// <para>
/// The chunk counts are kept as a prefix sum, so the segment at an index is a binary search over this array rather than a
/// walk over the archetypes before it.
/// </para>
/// </remarks>
internal sealed class QuerySnapshot
{
    /// <param name="repository">The repository the filter was run against.</param>
    /// <param name="filter">The component filter the query applies.</param>
    /// <param name="matching">The callback it selects archetypes with, when it has one.</param>
    /// <param name="includeDisabled">Whether archetypes carrying <see cref="Disabled"/> are iterated.</param>
    internal QuerySnapshot(EntityRepository repository, in ComponentFilter filter, ComponentTypesMatching? matching, bool includeDisabled)
    {
        Version = repository.StructureVersion;

        var archetypes = repository.Archetypes;
        var matched = new List<Archetype>();

        for (var i = 0; i < archetypes.Count; i++)
        {
            var archetype = archetypes[i];

            if (!includeDisabled && archetype.ContainsType(typeof(Disabled)))
            {
                continue;
            }

            if (matching is not null ? !matching(archetype.Types) : !archetype.MatchComponents(filter))
            {
                continue;
            }

            matched.Add(archetype);
        }

        Archetypes = matched;

        // The count per archetype is part of the snapshot: an archetype hands out the chunks it holds now, and a chunk
        // that appears later belongs to a layout made later, not to this one.
        var counts = new int[matched.Count];
        var prefix = new int[matched.Count + 1];

        for (var i = 0; i < matched.Count; i++)
        {
            counts[i] = matched[i].ChunkList.Count;
            prefix[i + 1] = prefix[i] + counts[i];
        }

        Counts = counts;
        Prefix = prefix;
    }

    /// <summary>
    /// Gets the matched archetypes, in the order the repository holds them.
    /// </summary>
    internal List<Archetype> Archetypes { get; }

    /// <summary>
    /// Gets the number of chunks each matched archetype held when the snapshot was taken.
    /// </summary>
    internal int[] Counts { get; }

    /// <summary>
    /// Gets the number of chunks before each matched archetype, with the total at the end.
    /// </summary>
    internal int[] Prefix { get; }

    /// <summary>
    /// Gets the structure counter the snapshot was taken at.
    /// </summary>
    internal int Version { get; }

    /// <summary>
    /// Gets the number of chunks the matched archetypes hold.
    /// </summary>
    internal int ChunkCount => Prefix[Prefix.Length - 1];

    /// <summary>
    /// Counts the chunks newer than a change version, or every chunk when there is no change filter.
    /// </summary>
    /// <param name="changedSince">The version a chunk must be newer than, or <see cref="ChunkLayout.NO_CHANGE_FILTER"/>.</param>
    /// <returns>The number of chunks.</returns>
    internal int Count(long changedSince)
    {
        if (changedSince == ChunkLayout.NO_CHANGE_FILTER)
        {
            return ChunkCount;
        }

        var count = 0;

        for (var i = 0; i < Archetypes.Count; i++)
        {
            var chunks = Archetypes[i].ChunkList;
            var limit = Counts[i];

            for (var j = 0; j < limit; j++)
            {
                if (chunks[j].WrittenVersion > changedSince)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
