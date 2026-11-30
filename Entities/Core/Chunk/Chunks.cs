using System.Collections;
using System.Runtime.CompilerServices;
using Gubbins.Unmanaged;
using Gubbins.Unsafe;

namespace Gubbins.Entities;

/// <summary>
/// Represents a collection of chunks that match a specific query, providing access to the components of those chunks in an efficient manner.
/// </summary>
/// <remarks>
/// The query is evaluated lazily over the repository's archetypes: creating a <see cref="Chunks"/> value does not allocate
/// a chunk list. Consequently it reflects archetypes and chunks added after the search was performed.
/// </remarks>
public partial struct Chunks
{
    /// <summary>
    /// The <see cref="ChangedSince"/> value that carries no change filter.
    /// </summary>
    private const long NO_CHANGE_FILTER = long.MinValue;

    /// <summary>
    /// The archetypes that were searched. Kept by reference so the query does not allocate.
    /// </summary>
    private readonly List<Archetype> m_Archetypes;

    /// <summary>
    /// The allocator used for the unmanaged snippet arrays produced by <see cref="GetLayout{T}"/>.
    /// </summary>
    private readonly Allocator m_Allocator;

    /// <summary>
    /// The component filter used when the query was created from a <see cref="ComponentFilter"/>.
    /// </summary>
    private readonly ComponentFilter m_Filter;

    /// <summary>
    /// The matching predicate used when the query was created from a <see cref="ComponentTypesMatching"/> callback.
    /// </summary>
    private readonly ComponentTypesMatching? m_Matching;

    /// <summary>
    /// The repository write clock, advanced by the chunks this query iterates with write access.
    /// </summary>
    private readonly ChangeClock m_Clock;

    /// <summary>
    /// The change version a chunk must be newer than to be iterated, or <see cref="NO_CHANGE_FILTER"/>.
    /// </summary>
    private readonly long m_ChangedSince;

    /// <summary>
    /// Whether archetypes that carry <see cref="Disabled"/> are iterated.
    /// </summary>
    private readonly bool m_IncludeDisabled;

    /// <summary>
    /// Whether taking a layout leaves the chunks unstamped, for a writer that reports its write itself later, such as
    /// one that dispatches the work to the device.
    /// </summary>
    private readonly bool m_Deferred;

    /// <summary>
    /// Gets the number of chunks in this collection.
    /// </summary>
    /// <remarks>
    /// Chunks skipped by the query's filters are not counted.
    /// </remarks>
    public int Count
    {
        get
        {
            if (m_Archetypes == null)
            {
                return 0;
            }

            var count = 0;
            for (var i = 0; i < m_Archetypes.Count; i++)
            {
                if (!Matches(m_Archetypes[i]))
                {
                    continue;
                }

                var chunks = m_Archetypes[i].ChunkList;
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

    /// <param name="archetypes">The repository's archetypes to query.</param>
    /// <param name="allocator">The allocator used for the component snippet arrays.</param>
    /// <param name="filter">The component filter to apply.</param>
    /// <param name="clock">The repository write clock, advanced by write-access iteration.</param>
    internal Chunks(List<Archetype> archetypes, Allocator allocator, ComponentFilter filter, ChangeClock clock)
        : this(archetypes, allocator, filter, null, clock, ContainsDisabled(filter.Includes)) { }

    /// <param name="archetypes">The repository's archetypes to query.</param>
    /// <param name="allocator">The allocator used for the component snippet arrays.</param>
    /// <param name="matching">The callback used to select archetypes.</param>
    /// <param name="clock">The repository write clock, advanced by write-access iteration.</param>
    internal Chunks(List<Archetype> archetypes, Allocator allocator, ComponentTypesMatching matching, ChangeClock clock)
        : this(archetypes, allocator, default, matching, clock, false) { }

    /// <param name="archetypes">The repository's archetypes to query.</param>
    /// <param name="allocator">The allocator used for the component snippet arrays.</param>
    /// <param name="filter">The component filter to apply.</param>
    /// <param name="matching">The callback used to select archetypes, when the query has one.</param>
    /// <param name="clock">The repository write clock, advanced by write-access iteration.</param>
    /// <param name="includeDisabled">Whether archetypes carrying <see cref="Disabled"/> are iterated.</param>
    private Chunks(List<Archetype> archetypes, Allocator allocator, ComponentFilter filter, ComponentTypesMatching? matching, ChangeClock clock, bool includeDisabled)
        : this(archetypes, allocator, filter, matching, clock, NO_CHANGE_FILTER, includeDisabled) { }

    /// <param name="archetypes">The repository's archetypes to query.</param>
    /// <param name="allocator">The allocator used for the component snippet arrays.</param>
    /// <param name="filter">The component filter to apply.</param>
    /// <param name="matching">The callback used to select archetypes, when the query has one.</param>
    /// <param name="clock">The repository write clock, advanced by write-access iteration.</param>
    /// <param name="changedSince">The change version a chunk must be newer than, or <see cref="NO_CHANGE_FILTER"/>.</param>
    /// <param name="includeDisabled">Whether archetypes carrying <see cref="Disabled"/> are iterated.</param>
    /// <param name="deferred">Whether taking a layout leaves the chunks unstamped.</param>
    private Chunks(List<Archetype> archetypes, Allocator allocator, ComponentFilter filter, ComponentTypesMatching? matching, ChangeClock clock, long changedSince, bool includeDisabled, bool deferred = false)
    {
        m_Archetypes = archetypes;
        m_Allocator = allocator;
        m_Filter = filter;
        m_Matching = matching;
        m_Clock = clock;
        m_ChangedSince = changedSince;
        m_IncludeDisabled = includeDisabled;
        m_Deferred = deferred;
    }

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
    public readonly Chunks ChangedSince(long version)
        => new(m_Archetypes, m_Allocator, m_Filter, m_Matching, m_Clock, version, m_IncludeDisabled, m_Deferred);

    /// <summary>
    /// Returns a read-only view of this query.
    /// </summary>
    /// <remarks>
    /// The view shares the filters of this query but exposes only read access: it iterates through
    /// <see cref="ReadOnlyChunkLayout{T}"/> and the read-only iteration overloads, cannot write component data, and
    /// never marks a chunk as changed. Its iteration methods share their names with the write-side ones, so
    /// <c>ForEach</c> and <c>ForEachAsync</c> exist on both sides and the receiver selects the access.
    /// </remarks>
    public readonly ReadOnlyChunks AsReadOnly()
        => new(new Chunks(m_Archetypes, m_Allocator, m_Filter, m_Matching, m_Clock, m_ChangedSince, m_IncludeDisabled));

    /// <summary>
    /// Returns a query that also iterates disabled entities.
    /// </summary>
    /// <remarks>
    /// Queries skip archetypes carrying <see cref="Disabled"/> unless their filter includes it, so a disabled entity
    /// disappears from every query without moving out of the repository. Use this to see them anyway, for example to
    /// list, enable or delete them.
    /// </remarks>
    public readonly Chunks IncludeDisabled()
        => new(m_Archetypes, m_Allocator, m_Filter, m_Matching, m_Clock, m_ChangedSince, true, m_Deferred);

    /// <summary>
    /// Returns the same query with taking a layout leaving the chunks unstamped.
    /// </summary>
    /// <remarks>
    /// A CPU iteration stamps a chunk as it takes the layout, which is the right moment for a write that already
    /// happened. A writer whose write happens outside the iteration, such as one that records a device dispatch and
    /// runs it later, takes its layouts from this query and reports the write with <see cref="MarkWritten"/> once the
    /// write is finished.
    /// </remarks>
    /// <returns>The query.</returns>
    public readonly Chunks Deferred()
        => new(m_Archetypes, m_Allocator, m_Filter, m_Matching, m_Clock, m_ChangedSince, m_IncludeDisabled, true);

    /// <summary>
    /// Stamps every chunk this query matches as written now.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the other half of <see cref="Deferred"/>: a writer takes its layouts without stamping them, writes the
    /// bytes some other way, and calls this once the write is finished. That is what puts the write on the repository's
    /// timeline, so a reader that captured a version before the write cannot miss it and cannot observe it half done.
    /// </para>
    /// <para>
    /// One version is taken for the whole call, so one pass is one point in the write timeline.
    /// </para>
    /// </remarks>
    public void MarkWritten()
    {
        if (m_Archetypes is null)
        {
            return;
        }

        var version = m_Clock.Next();

        for (var i = 0; i < m_Archetypes.Count; i++)
        {
            var archetype = m_Archetypes[i];

            if (!Matches(archetype))
            {
                continue;
            }

            var chunks = archetype.ChunkList;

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
    /// Determines whether <paramref name="archetype"/> matches this query.
    /// </summary>
    /// <param name="archetype">The archetype to test.</param>
    /// <returns><see langword="true"/> if the archetype matches; otherwise, <see langword="false"/>.</returns>
    /// <remarks>
    /// A disabled entity is stored in an archetype that carries <see cref="Disabled"/>, so skipping those archetypes is
    /// what makes a disabled entity invisible to a query. A filter that includes <see cref="Disabled"/> keeps them.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly bool Matches(Archetype archetype)
        => (m_IncludeDisabled || !archetype.ContainsType(typeof(Disabled)))
        && (m_Matching?.Invoke(archetype.Types) ?? archetype.MatchComponents(m_Filter));

    /// <summary>
    /// Determines whether <paramref name="chunk"/> is new enough for this query's change filter.
    /// </summary>
    /// <param name="chunk">The chunk to test.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private readonly bool IsChanged(Chunk chunk) => m_ChangedSince == NO_CHANGE_FILTER || chunk.WrittenVersion > m_ChangedSince;

    /// <summary>
    /// Determines whether the specified component list contains <see cref="Disabled"/>.
    /// </summary>
    /// <param name="types">The component types of a filter.</param>
    private static bool ContainsDisabled(ReadOnlySpan<Type> types)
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
