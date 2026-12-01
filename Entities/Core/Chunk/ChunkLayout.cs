using System.Runtime.CompilerServices;

namespace Gubbins.Entities;

/// <summary>
/// Represents a collection of chunks that match a specific query, providing access to the components of those chunks in an efficient manner.
/// </summary>
/// <remarks>
/// <para>
/// The filter is evaluated once per structural change of the repository rather than once per access: the repository keeps
/// the archetypes a filter matched beside it, and the query reads that list. Adding entities to an existing chunk does not
/// change which chunks the query matches; creating an archetype or a chunk does, and that is what makes the list stale.
/// </para>
/// <para>
/// A query is still a value that allocates nothing of its own and owns nothing: the list it reads belongs to the
/// repository and lives as long as the repository does.
/// </para>
/// </remarks>
public readonly partial struct ChunkLayout
{
    /// <summary>
    /// The <see cref="ChangedSince"/> value that carries no change filter.
    /// </summary>
    internal const long NO_CHANGE_FILTER = long.MinValue;

    /// <summary>
    /// The archetypes this query matched, kept by the repository and rebuilt when the structure changes.
    /// </summary>
    private readonly QueryCache m_Query;

    /// <summary>
    /// The repository write clock, advanced by the chunks this query iterates with write access.
    /// </summary>
    private readonly ChangeClock m_Clock;

    /// <summary>
    /// The change version a chunk must be newer than to be iterated, or <see cref="NO_CHANGE_FILTER"/>.
    /// </summary>
    private readonly long m_ChangedSince;

    /// <summary>
    /// Whether taking a layout leaves the chunks unstamped, for a writer that reports its write itself later, such as
    /// one that dispatches the work to the device.
    /// </summary>
    private readonly bool m_Deferred;

    /// <param name="query">The cached match this query reads.</param>
    /// <param name="clock">The repository write clock, advanced by write-access iteration.</param>
    /// <param name="changedSince">The change version a chunk must be newer than, or <see cref="NO_CHANGE_FILTER"/>.</param>
    /// <param name="deferred">Whether taking the segments leaves the chunks unstamped.</param>
    internal ChunkLayout(QueryCache query, ChangeClock clock, long changedSince, bool deferred)
    {
        m_Query = query;
        m_Clock = clock;
        m_ChangedSince = changedSince;
        m_Deferred = deferred;
    }

    /// <summary>
    /// Gets the query the repository keeps for the filter this view was made from.
    /// </summary>
    internal QueryCache Query => m_Query;

    /// <summary>
    /// Gets the archetypes this query matched, rebuilt when the structure changed.
    /// </summary>
    internal List<Archetype> Matched => m_Query.Fresh();

    /// <summary>
    /// Gets the number of chunks in this collection.
    /// </summary>
    /// <remarks>
    /// ChunkLayout skipped by the query's filters are not counted. Without a change filter the count is the one the query
    /// cached, so reading it in a loop is free; with one, it is a walk over the matched chunks.
    /// </remarks>
    public int Count
    {
        get
        {
            if (m_ChangedSince == NO_CHANGE_FILTER)
            {
                return m_Query.ChunkCount;
            }

            var archetypes = m_Query.Fresh();
            var count = 0;

            for (var i = 0; i < archetypes.Count; i++)
            {
                var chunks = archetypes[i].ChunkList;

                for (var j = 0; j < chunks.Count; j++)
                {
                    if (IsChanged(chunks[j]))
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    internal int SegmentCount => Count;

    /// <summary>
    /// Returns a query that only iterates chunks written after <paramref name="version"/>, which is the change filter
    /// that skips the chunks nothing touched.
    /// </summary>
    /// <param name="version">
    /// The version a chunk must be newer than, which is the position the caller captured before its previous pass: it
    /// reads <see cref="EntityRepository.Version"/> before filtering and keeps that value in a field of its own.
    /// </param>
    /// <remarks>
    /// A chunk whose <see cref="Chunk.WrittenVersion"/> is not newer than <paramref name="version"/> is not iterated and
    /// not counted. Every write takes a fresh version from the repository's clock, so a value captured before a write
    /// always selects it, and one captured after the write never does twice.
    /// </remarks>
    public readonly ChunkLayout ChangedSince(long version) => new(m_Query, m_Clock, version, m_Deferred);

    /// <summary>
    /// Returns a read-only view of this query.
    /// </summary>
    /// <remarks>
    /// The view shares the filters of this query but exposes only read access: it iterates through
    /// <see cref="ReadOnlyChunkSegments{T}"/> and the read-only iteration overloads, cannot write component data, and
    /// never marks a chunk as changed. Its iteration methods share their names with the write-side ones, so
    /// <c>ForEach</c> and <c>ForEachAsync</c> exist on both sides and the receiver selects the access.
    /// </remarks>
    public readonly ReadOnlyChunkLayout AsReadOnly() => new(this);

    /// <summary>
    /// Returns a query that also iterates disabled entities.
    /// </summary>
    /// <remarks>
    /// Queries skip archetypes carrying <see cref="Disabled"/> unless their filter includes it, so a disabled entity
    /// disappears from every query without moving out of the repository. Use this to see them anyway, for example to
    /// list, enable or delete them.
    /// </remarks>
    public readonly ChunkLayout IncludeDisabled()
        => m_Query.Repository.View(m_Query.Filter, m_Query.Matching, true, m_ChangedSince, m_Deferred);

    /// <summary>
    /// Returns the same query with taking the segments leaving the chunks unstamped.
    /// </summary>
    /// <remarks>
    /// A CPU iteration stamps a chunk as it takes its segments, which is the right moment for a write that already
    /// happened. A writer whose write happens outside the iteration, such as one that records a device dispatch and
    /// runs it later, takes its segments from this query and reports the write with <see cref="MarkWritten"/> once the
    /// write is finished.
    /// </remarks>
    /// <returns>The query.</returns>
    public readonly ChunkLayout Deferred() => new(m_Query, m_Clock, m_ChangedSince, true);

    /// <summary>
    /// Stamps every chunk this query matches as written now.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the other half of <see cref="Deferred"/>: a writer takes the segments without stamping them, writes the
    /// bytes some other way, and calls this once the write is finished. That is what puts the write on the repository's
    /// timeline, so a reader that captured a version before the write cannot miss it and cannot observe it half done.
    /// </para>
    /// <para>
    /// One version is taken for the whole call, so one pass is one point in the write timeline.
    /// </para>
    /// </remarks>
    public void MarkWritten()
    {
        var archetypes = m_Query.Fresh();
        var version = m_Clock.Next();

        for (var i = 0; i < archetypes.Count; i++)
        {
            var chunks = archetypes[i].ChunkList;

            for (var j = 0; j < chunks.Count; j++)
            {
                if (IsChanged(chunks[j]))
                {
                    chunks[j].MarkWritten(version);
                }
            }
        }
    }

    /// <summary>
    /// Determines whether <paramref name="chunk"/> is new enough for this query's change filter.
    /// </summary>
    /// <param name="chunk">The chunk to test.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal readonly bool IsChanged(Chunk chunk) => m_ChangedSince == NO_CHANGE_FILTER || chunk.WrittenVersion > m_ChangedSince;

    /// <summary>
    /// Determines whether the specified component list contains <see cref="Disabled"/>.
    /// </summary>
    /// <param name="types">The component types of a filter.</param>
    internal static bool ContainsDisabled(ReadOnlySpan<Type> types)
    {
        for (var i = 0; i < types.Length; i++)
        {
            if (types[i] == typeof(Disabled))
            {
                return true;
            }
        }

        return false;
    }
}
