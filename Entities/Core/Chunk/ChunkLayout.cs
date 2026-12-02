using System.Runtime.CompilerServices;

namespace Gubbins.Entities;

/// <summary>
/// Represents a collection of chunks that match a specific query, providing access to the components of those chunks in an efficient manner.
/// </summary>
/// <remarks>
/// <para>
/// A layout is counted when it is made: the filter runs, the matched chunks are counted with the change filter applied,
/// and that number is what <see cref="SegmentCount"/> reads for the rest of the layout's life. The segments it hands out come
/// from the same match, so the count a loop reads and the last segment it walks belong to one moment.
/// </para>
/// <para>
/// Counting once is what makes it a value rather than a view that asks the repository again on every access. Adding
/// entities to a chunk the layout already holds is visible through its segments, because a chunk is storage the layout
/// points at; a chunk or an archetype that appears later is not, and a layout made afterwards is the one that holds it.
/// </para>
/// <para>
/// The filter itself runs once per structural change rather than once per layout: the repository keeps the match beside
/// it, and making a layout of the same filter while nothing has changed reads the match it already has.
/// </para>
/// </remarks>
public readonly partial struct ChunkLayout
{
    /// <summary>
    /// The <see cref="ChangedSince"/> value that carries no change filter.
    /// </summary>
    internal const long NO_CHANGE_FILTER = long.MinValue;

    /// <summary>
    /// The archetypes this query matched, kept by the repository and matched again when the structure changes.
    /// </summary>
    private readonly QueryCache m_Query;

    /// <summary>
    /// The match the layout was counted from. It is replaced rather than mutated when the structure changes, so the
    /// layout keeps reading the archetypes it counted.
    /// </summary>
    private readonly QuerySnapshot m_Snapshot;

    /// <summary>
    /// The number of chunks the layout was made with, which the change filter has already been applied to.
    /// </summary>
    private readonly int m_Count;

    /// <summary>
    /// The repository write clock, advanced by the chunks this query iterates with write access.
    /// </summary>
    private readonly ChangeClock m_Clock;

    /// <summary>
    /// The change version a chunk must be newer than to be iterated, or <see cref="NO_CHANGE_FILTER"/>.
    /// </summary>
    private readonly long m_ChangedSince;

    /// <summary>
    /// Whether taking a layout leaves the chunks unmarked, for a writer that reports its write itself later, such as
    /// one that dispatches the work to the device.
    /// </summary>
    private readonly bool m_Deferred;

    /// <param name="query">The cached match this query reads.</param>
    /// <param name="clock">The repository write clock, advanced by write-access iteration.</param>
    /// <param name="changedSince">The change version a chunk must be newer than, or <see cref="NO_CHANGE_FILTER"/>.</param>
    /// <param name="deferred">Whether taking the segments leaves the chunks unmarked.</param>
    internal ChunkLayout(QueryCache query, ChangeClock clock, long changedSince, bool deferred)
    {
        m_Query = query;
        m_Snapshot = query.Current();
        m_Count = m_Snapshot.Count(changedSince);
        m_Clock = clock;
        m_ChangedSince = changedSince;
        m_Deferred = deferred;
    }

    /// <summary>
    /// Gets the query the repository keeps for the filter this view was made from.
    /// </summary>
    internal QueryCache Query => m_Query;

    /// <summary>
    /// Gets the archetypes this query matched when it was made.
    /// </summary>
    internal List<Archetype> Matched => m_Snapshot.Archetypes;

    /// <summary>
    /// Gets the number of chunks before each matched archetype, with the total at the end.
    /// </summary>
    internal int[] Prefix => m_Snapshot.Prefix;

    /// <summary>
    /// Gets the number of chunks one matched archetype held when the layout was made.
    /// </summary>
    /// <param name="archetypeIndex">The index of the archetype in the match.</param>
    /// <returns>The number of chunks.</returns>
    internal int ChunkCountOf(int archetypeIndex) => m_Snapshot.Counts[archetypeIndex];

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    /// <remarks>
    /// The count is taken when the layout is made, change filter and all, so reading it costs nothing and a loop over the
    /// segments never walks the repository to decide where it ends.
    /// </remarks>
    public int SegmentCount => m_Count;

    /// <summary>
    /// Gets the number of entities in the segments the query matched and the filter kept.
    /// </summary>
    /// <remarks>
    /// Every column of a chunk holds one element per entity, so the count is the number of entities in the matched chunks and
    /// not depend on a component type. Counting it per type would resolve a column to read a length that is the same for
    /// all of them. Reading it walks the matched chunks, because a chunk grows as entities are added to it.
    /// </remarks>
    public int ElementCount
    {
        get
        {
            var archetypes = m_Snapshot.Archetypes;
            var count = 0;

            for (var i = 0; i < archetypes.Count; i++)
            {
                var chunks = archetypes[i].ChunkList;
                var limit = m_Snapshot.Counts[i];

                for (var j = 0; j < limit; j++)
                {
                    if (IsChanged(chunks[j]))
                    {
                        count += chunks[j].Count;
                    }
                }
            }

            return count;
        }
    }

    /// <summary>
    /// Returns a query that only iterates chunks written after <paramref name="version"/>, which is the change filter
    /// that skips the chunks nothing touched.
    /// </summary>
    /// <param name="version">
    /// The version a chunk must have been written after, which is the position the caller captured before its previous
    /// pass: it reads <see cref="EntityRepository.Version"/> before filtering and keeps that value in a field of its own.
    /// </param>
    /// <remarks>
    /// A chunk that nothing has written since <paramref name="version"/> is not iterated and not counted. Every write takes
    /// a fresh version, so a value captured before a write selects that write on the next pass, and a value captured after
    /// it never selects the same write twice.
    /// </remarks>
    public readonly ChunkLayout ChangedSince(long version) => new(m_Query, m_Clock, version, m_Deferred);

    /// <summary>
    /// Returns a read-only view of this query.
    /// </summary>
    /// <remarks>
    /// The view shares the filters of this query but exposes only read access: it iterates through
    /// <see cref="ReadOnlyChunkSegments{T}"/> and the read-only iteration overloads, cannot write component data, and
    /// never marks a chunk as written. Its iteration methods share their names with the write-side ones, so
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
    public readonly ChunkLayout IncludeDisabled() => m_Query.Repository.View(m_Query.Filter, m_Query.Matching, true, m_ChangedSince, m_Deferred);

    /// <summary>
    /// Returns the same query, but taking its segments does not mark them as written.
    /// </summary>
    /// <remarks>
    /// A write query marks its chunks as written when the caller takes the segments, which is the right moment for a write
    /// that already happened. A caller whose write happens outside the iteration — it records a device dispatch now and
    /// the device runs it afterwards — takes its segments from this query and reports the write with
    /// <see cref="MarkWritten"/> once the write has finished.
    /// </remarks>
    /// <returns>The query.</returns>
    public readonly ChunkLayout Deferred() => new(m_Query, m_Clock, m_ChangedSince, true);

    /// <summary>
    /// Marks every chunk this query matches as written, at one version.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the other half of <see cref="Deferred"/>: the caller takes the segments without them being marked, writes the
    /// bytes some other way, and calls this once the write has finished. That is what puts the write on the repository's
    /// timeline, so a reader that captured a version before the write cannot miss it and cannot observe it half done.
    /// </para>
    /// <para>
    /// One version is taken for the whole call, so one pass is one point in the write timeline.
    /// </para>
    /// </remarks>
    public void MarkWritten()
    {
        var archetypes = m_Snapshot.Archetypes;
        var version = m_Clock.Next();

        for (var i = 0; i < archetypes.Count; i++)
        {
            var chunks = archetypes[i].ChunkList;
            var limit = m_Snapshot.Counts[i];

            for (var j = 0; j < limit; j++)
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