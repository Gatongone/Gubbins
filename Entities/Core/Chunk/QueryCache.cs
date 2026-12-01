namespace Gubbins.Entities;

/// <summary>
/// The archetypes one filter matched, walked once per structural change instead of once per access.
/// </summary>
/// <remarks>
/// <para>
/// A query used to test the filter against every archetype of the repository on each of its accesses, so a loop that
/// read <c>Count</c> per element tested the whole repository per element. This cache is the fix: the filter runs when the
/// structure changes, and the accesses read the list it produced.
/// </para>
/// <para>
/// The list is the matched archetypes rather than the matched chunks, because a segment is addressed through its
/// archetype: the column of a component type is resolved once per archetype, not once per chunk. The chunk counts of the
/// list are kept beside it as a prefix sum, which is what makes the n-th segment a binary search instead of a walk.
/// </para>
/// </remarks>
internal sealed class QueryCache
{
    private readonly EntityRepository m_Repository;
    private int m_Version = -1;

    /// <param name="repository">The repository the query walks.</param>
    /// <param name="filter">The component filter it applies.</param>
    /// <param name="matching">The callback it selects archetypes with, when it has one.</param>
    /// <param name="includeDisabled">Whether archetypes carrying <see cref="Disabled"/> are iterated.</param>
    internal QueryCache(EntityRepository repository, in ComponentFilter filter, ComponentTypesMatching? matching, bool includeDisabled)
    {
        m_Repository = repository;
        Filter = filter;
        Matching = matching;
        IncludeDisabled = includeDisabled;
    }

    /// <summary>
    /// Gets the component filter the query applies.
    /// </summary>
    internal ComponentFilter Filter { get; }

    /// <summary>
    /// Gets the callback the query selects archetypes with, or <see langword="null"/> when it uses the filter.
    /// </summary>
    internal ComponentTypesMatching? Matching { get; }

    /// <summary>
    /// Gets whether archetypes carrying <see cref="Disabled"/> are iterated.
    /// </summary>
    internal bool IncludeDisabled { get; }

    /// <summary>
    /// Gets the repository the query walks.
    /// </summary>
    internal EntityRepository Repository => m_Repository;

    /// <summary>
    /// Gets the archetypes the filter matched, rebuilt when the structure changed since they were walked.
    /// </summary>
    internal List<Archetype> Archetypes { get; } = [];

    /// <summary>
    /// Gets the number of chunks before each matched archetype, with the total at the end.
    /// </summary>
    /// <remarks>
    /// <c>Prefix[i]</c> is the number of chunks in the archetypes before index <c>i</c>, so the segment at an index is
    /// found by looking for the last archetype whose prefix is not greater than it.
    /// </remarks>
    internal int[] Prefix { get; private set; } = [0];

    /// <summary>
    /// Gets the number of chunks the matched archetypes hold.
    /// </summary>
    internal int ChunkCount
    {
        get
        {
            Fresh();

            return Prefix[Prefix.Length - 1];
        }
    }

    /// <summary>
    /// Rebuilds the matched archetypes when the structure changed, and otherwise returns them as they are.
    /// </summary>
    /// <returns>The matched archetypes.</returns>
    internal List<Archetype> Fresh()
    {
        if (m_Version == m_Repository.StructureVersion)
        {
            return Archetypes;
        }

        Archetypes.Clear();

        var archetypes = m_Repository.Archetypes;

        for (var i = 0; i < archetypes.Count; i++)
        {
            var archetype = archetypes[i];

            if (!IncludeDisabled && archetype.ContainsType(typeof(Disabled)))
            {
                continue;
            }

            if (Matching is not null ? !Matching(archetype.Types) : !archetype.MatchComponents(Filter))
            {
                continue;
            }

            Archetypes.Add(archetype);
        }

        var prefix = new int[Archetypes.Count + 1];

        for (var i = 0; i < Archetypes.Count; i++)
        {
            prefix[i + 1] = prefix[i] + Archetypes[i].ChunkList.Count;
        }

        Prefix = prefix;
        m_Version = m_Repository.StructureVersion;

        return Archetypes;
    }
}
