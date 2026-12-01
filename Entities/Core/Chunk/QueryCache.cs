namespace Gubbins.Entities;

/// <summary>
/// The filter one query applies, and the snapshot it matched the last time it was asked.
/// </summary>
/// <remarks>
/// <para>
/// The repository keeps one of these per filter it is asked for, so a filter runs when the structure changes rather than
/// on every access. The snapshot it matched is what a layout is made from, and it is replaced rather than mutated, so a
/// layout that is still in a loop keeps reading the archetypes it was counted from.
/// </para>
/// <para>
/// A snapshot is only rebuilt when an archetype or a chunk appeared. Adding entities to a chunk the query already matched
/// changes nothing it holds, so a frame of inserts into one chunk costs no rebuild.
/// </para>
/// </remarks>
internal sealed class QueryCache
{
    private readonly EntityRepository m_Repository;
    private QuerySnapshot? m_Current;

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
    /// Gets the snapshot the filter matched, matching it again when the structure changed since it was taken.
    /// </summary>
    /// <returns>The snapshot.</returns>
    internal QuerySnapshot Current()
    {
        if (m_Current is not null && m_Current.Version == m_Repository.StructureVersion)
        {
            return m_Current;
        }

        m_Current = new QuerySnapshot(m_Repository, Filter, Matching, IncludeDisabled);

        return m_Current;
    }
}
