using System.Runtime.CompilerServices;

namespace Gubbins.Entities;

/// <summary>
/// The segments of one component type across the chunks a query matched, walked straight from the chunks.
/// </summary>
/// <remarks>
/// <para>
/// A segment is resolved from the chunk it belongs to, so nothing is allocated and there is nothing to dispose: a
/// loop that runs every frame can hold a view without a <c>using</c> and cannot leak it.
/// </para>
/// <para>
/// Enumerating resolves the column once per archetype and visits each chunk once. Indexing resolves a segment by
/// walking the matched archetypes, so a sequential loop should enumerate, and only a caller that has to split the
/// segments across workers should index.
/// </para>
/// </remarks>
/// <typeparam name="T">The component type.</typeparam>
public readonly struct ChunkSegments<T> where T : unmanaged
{
    private readonly ChunkLayout m_Chunks;
    private readonly int         m_Count;

    internal ChunkSegments(ChunkLayout chunks)
    {
        m_Chunks = chunks;
        m_Count  = chunks.SegmentCount;
    }

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    /// <remarks>
    /// The count is taken once, when the view is made, so reading it in the condition of a loop costs nothing. It is the
    /// count of the chunks the query matched when the view was made, which is what a loop over the segments indexes into.
    /// </remarks>
    public int Count
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => m_Count;
    }


    /// <summary>
    /// Gets the number of elements across every segment, which costs one walk over the chunks.
    /// </summary>
    public int ElementCount
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => m_Chunks.ElementCount;
    }

    /// <summary>
    /// Walks the segments in the order the query returns the chunks.
    /// </summary>
    /// <returns>An enumerator over the segments.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkLayout.SegmentEnumerator<T> GetEnumerator() => new(m_Chunks);

    /// <summary>
    /// Walks the segments from one of them on, which is how a worker takes the part of the range it owns.
    /// </summary>
    /// <param name="start">The first segment to walk.</param>
    /// <returns>An enumerator positioned on <paramref name="start"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkLayout.SegmentEnumerator<T> From(int start) => new(m_Chunks, start);

    /// <summary>
    /// Gets the components as one sequence over every segment, which is a convenience for tooling and tests.
    /// </summary>
    /// <remarks>
    /// This is a walk, not an index: reaching element <c>i</c> visits the segments before it. A loop over every element
    /// should enumerate the segments instead.
    /// </remarks>
    public ChunkLayout.SegmentElements<T> Elements
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new(m_Chunks);
    }
}

/// <summary>
/// The segments of one component type across the chunks a read-only query matched, walked straight from the chunks.
/// </summary>
/// <typeparam name="T">The component type.</typeparam>
public readonly struct ReadOnlyChunkSegments<T> where T : unmanaged
{
    private readonly ChunkLayout m_Chunks;
    private readonly int         m_Count;

    internal ReadOnlyChunkSegments(ChunkLayout chunks)
    {
        m_Chunks = chunks;
        m_Count  = chunks.SegmentCount;
    }

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    /// <remarks>The count is taken once, when the view is made, so reading it in a loop costs nothing.</remarks>
    public int Count => m_Count;


    /// <summary>
    /// Gets the number of elements across every segment, which costs one walk over the chunks.
    /// </summary>
    public int ElementCount => m_Chunks.ElementCount;

    /// <summary>
    /// Walks the segments in the order the query returns the chunks.
    /// </summary>
    /// <returns>An enumerator over the segments.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkLayout.SegmentEnumerator<T> GetEnumerator() => new(m_Chunks);

    /// <summary>
    /// Walks the segments from one of them on, which is how a worker takes the part of the range it owns.
    /// </summary>
    /// <param name="start">The first segment to walk.</param>
    /// <returns>An enumerator positioned on <paramref name="start"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkLayout.SegmentEnumerator<T> From(int start) => new(m_Chunks, start);

    /// <summary>
    /// Gets the components as one sequence over every segment, which is a convenience for tooling and tests.
    /// </summary>
    public ReadOnlyChunkLayout.ReadOnlySegmentElements<T> Elements
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => new(new ReadOnlyChunkLayout(m_Chunks));
    }
}

/// <summary>
/// The segment view a write query hands out, which is the half of <see cref="ChunkLayout"/> that adds one.
/// </summary>
readonly partial struct ChunkLayout
{
    /// <summary>
    /// Gets the segments of <typeparamref name="T"/> without building a layout.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <returns>A view over the segments of every chunk the query matched.</returns>
    /// <remarks>
    /// This is a write access and stamps the chunks the same way taking a layout does: one version for the whole set.
    /// A <see cref="Deferred"/> query leaves them unstamped, because its writer reports the write itself once it lands.
    /// The view owns nothing, so a system can hold it for the length of a loop and never needs a <c>using</c>.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkSegments<T> Segments<T>() where T : unmanaged
    {
        if (!m_Deferred)
        {
            MarkWritten();
        }

        return new ChunkSegments<T>(this);
    }

    /// <summary>
    /// Gets the number of entities in the segments the query matched and the filter kept.
    /// </summary>
    /// <remarks>
    /// Every column of a chunk holds one element per entity, so the count is the entities of the matched chunks and does
    /// not depend on a component type. Counting it per type would resolve a column to read a length that is the same for
    /// all of them. Reading it walks the matched chunks, because a chunk grows as entities are added to it.
    /// </remarks>
    internal int ElementCount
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
    /// Resolves one segment of <typeparamref name="T"/> by its index.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="index">The segment index, in the order the query returns the chunks.</param>
    /// <remarks>
    /// Without a change filter the index is looked up in the prefix sum the query keeps beside its matched archetypes, so
    /// it costs a binary search rather than a walk. With a change filter the index counts the changed chunks, which is a
    /// walk over the chunks the query already matched.
    /// </remarks>
    internal readonly Span<T> Segment<T>(int index) where T : unmanaged
    {
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var archetypes = m_Snapshot.Archetypes;

        if (m_ChangedSince == NO_CHANGE_FILTER)
        {
            var prefix = m_Snapshot.Prefix;
            var low = 0;
            var high = archetypes.Count - 1;

            // The first archetype whose prefix end is past the index is the one that holds it; a prefix that does not
            // end past it means the index is past the last chunk.
            while (low < high)
            {
                var middle = (low + high) / 2;

                if (prefix[middle + 1] > index)
                {
                    high = middle;
                }
                else
                {
                    low = middle + 1;
                }
            }

            if (high < 0 || index >= prefix[low + 1])
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            var archetype = archetypes[low];

            return archetype.ChunkList[index - prefix[low]].GetAllAt<T>(archetype.ResolveColumn<T>()).Span;
        }

        var remaining = index;

        for (var i = 0; i < archetypes.Count; i++)
        {
            var archetype = archetypes[i];
            var chunks = archetype.ChunkList;
            var column = archetype.ResolveColumn<T>();

            for (var j = 0; j < chunks.Count; j++)
            {
                if (!IsChanged(chunks[j]))
                {
                    continue;
                }

                if (remaining == 0)
                {
                    return chunks[j].GetAllAt<T>(column).Span;
                }

                remaining--;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>
    /// The components of one type as one sequence over every segment, addressed by element rather than by segment.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    public readonly struct SegmentElements<T> where T : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal SegmentElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Gets the number of elements across every segment.
        /// </summary>
        public int Count => m_Chunks.ElementCount;


        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of a component type, holding a segment cursor.
        /// </summary>
        public ref struct Enumerator
        {
            private SegmentEnumerator<T> m_Segments;
            private Span<T>              m_Current;
            private int                  m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments = new SegmentEnumerator<T>(chunks);
                m_Current  = default;
                m_Index    = 0;
            }

            /// <summary>
            /// Gets the element the cursor is on.
            /// </summary>
            public readonly ref T Current => ref m_Current[m_Index - 1];

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                while (m_Index >= m_Current.Length)
                {
                    if (!m_Segments.MoveNext())
                    {
                        return false;
                    }

                    m_Current = m_Segments.Current;
                    m_Index   = 0;
                }

                m_Index++;
                return true;
            }
        }
    }

    /// <summary>
    /// Walks the segments of <typeparamref name="T"/>, holding a cursor rather than a list.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    public ref struct SegmentEnumerator<T> where T : unmanaged
    {
        private readonly ChunkLayout m_Chunks;
        private          int         m_Archetype;
        private          int         m_Chunk;
        private          int         m_Column;
        private          Span<T>     m_Current;

        internal SegmentEnumerator(ChunkLayout chunks)
        {
            m_Chunks    = chunks;
            m_Archetype = 0;
            m_Chunk     = -1;
            m_Column    = -1;
            m_Current   = default;
        }

        /// <summary>
        /// Starts the cursor on a segment rather than before the first one, so a worker can take a part of the range
        /// without being handed a list to index.
        /// </summary>
        /// <param name="chunks">The chunks the segments come from.</param>
        /// <param name="start">The first segment to walk.</param>
        internal SegmentEnumerator(ChunkLayout chunks, int start)
        {
            this = new SegmentEnumerator<T>(chunks);

            for (var skipped = 0; skipped < start; skipped++)
            {
                if (!MoveNext())
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Gets the segment the cursor is on.
        /// </summary>
        public readonly Span<T> Current => m_Current;

        /// <summary>
        /// Advances the cursor to the next segment.
        /// </summary>
        /// <returns><see langword="true"/> while there is a segment left.</returns>
        public bool MoveNext()
        {
            var archetypes = m_Chunks.Matched;

            while (m_Archetype < archetypes.Count)
            {
                var archetype = archetypes[m_Archetype];

                // The column is resolved once per archetype: m_Chunk is -1 only while the cursor has not entered one,
                // and entering is the only thing that has to look at it.
                if (m_Chunk < 0)
                {
                    m_Column = archetype.ResolveColumn<T>();
                    m_Chunk  = 0;
                }

                var chunks = archetype.ChunkList;
                var limit = m_Chunks.ChunkCountOf(m_Archetype);

                for (; m_Chunk < limit; m_Chunk++)
                {
                    if (!m_Chunks.IsChanged(chunks[m_Chunk]))
                    {
                        continue;
                    }

                    m_Current = chunks[m_Chunk].GetAllAt<T>(m_Column).Span;
                    m_Chunk++;
                    return true;
                }

                m_Archetype++;
                m_Chunk  = -1;
                m_Column = -1;
            }

            return false;
        }
    }
}

/// <summary>
/// The segment view a read query hands out, which is the half of <see cref="ReadOnlyChunkLayout"/> that adds one.
/// </summary>
readonly partial struct ReadOnlyChunkLayout
{
    /// <summary>
    /// Gets the segments of <typeparamref name="T"/> without building a layout and without taking write access.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <returns>A read-only view over the segments of every chunk the query matched.</returns>
    public ReadOnlyChunkSegments<T> Segments<T>() where T : unmanaged => new(m_Chunks);

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    internal readonly int SegmentCount => m_Chunks.SegmentCount;

    /// <summary>
    /// Gets the number of elements across every segment, which costs one walk over the chunks.
    /// </summary>
    internal readonly int ElementCount => m_Chunks.ElementCount;

    /// <summary>
    /// Resolves one segment of <typeparamref name="T"/> by its index, read-only.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="index">The segment index, in the order the query returns the chunks.</param>
    internal readonly ReadOnlySpan<T> Segment<T>(int index) where T : unmanaged => m_Chunks.Segment<T>(index);

    /// <summary>
    /// The components of one type as one read-only sequence over every segment, addressed by element rather than by
    /// segment.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    public readonly struct ReadOnlySegmentElements<T> where T : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ReadOnlySegmentElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Gets the number of elements across every segment.
        /// </summary>
        public int Count => m_Chunks.ElementCount;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of a component type, holding a segment cursor.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T> m_Segments;
            private ReadOnlySpan<T>                  m_Current;
            private int                              m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments = chunks.Segments<T>().GetEnumerator();
                m_Current  = default;
                m_Index    = 0;
            }

            /// <summary>
            /// Gets the element the cursor is on.
            /// </summary>
            public readonly T Current => m_Current[m_Index - 1];

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                while (m_Index >= m_Current.Length)
                {
                    if (!m_Segments.MoveNext())
                    {
                        return false;
                    }

                    m_Current = m_Segments.Current;
                    m_Index   = 0;
                }

                m_Index++;
                return true;
            }
        }
    }
}