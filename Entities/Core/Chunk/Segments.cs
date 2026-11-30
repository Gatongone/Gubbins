namespace Gubbins.Entities;

/// <summary>
/// The segments of one component type across the chunks a query matched, walked straight from the chunks.
/// </summary>
/// <remarks>
/// <para>
/// This is the iteration <see cref="Chunks.GetLayout{T}"/> gives, without the list it builds: a segment is resolved
/// from the chunk it belongs to, so nothing is allocated and there is nothing to dispose. A layout owns an unmanaged
/// snippet array that its caller has to release; a view owns nothing, which is why a loop that runs every frame can
/// hold one without a <c>using</c> and cannot leak it.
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
    private readonly Chunks m_Chunks;

    internal ChunkSegments(Chunks chunks) => m_Chunks = chunks;

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    public int Count => m_Chunks.SegmentCount;

    /// <summary>
    /// Gets the components of one segment.
    /// </summary>
    /// <param name="index">The segment index, in the order the query returns the chunks.</param>
    public Span<T> this[int index] => m_Chunks.Segment<T>(index);

    /// <summary>
    /// Gets the number of elements across every segment, which costs one walk over the chunks.
    /// </summary>
    public int ElementCount => m_Chunks.ElementCount<T>();

    /// <summary>
    /// Walks the segments in the order the query returns the chunks.
    /// </summary>
    /// <returns>An enumerator over the segments.</returns>
    public Chunks.SegmentEnumerator<T> GetEnumerator() => new(m_Chunks);

    /// <summary>
    /// Walks the segments from one of them on, which is how a worker takes the part of the range it owns.
    /// </summary>
    /// <param name="start">The first segment to walk.</param>
    /// <returns>An enumerator positioned on <paramref name="start"/>.</returns>
    public Chunks.SegmentEnumerator<T> From(int start) => new Chunks.SegmentEnumerator<T>(m_Chunks, start);

    /// <summary>
    /// Gets the components as one sequence over every segment, which is a convenience for tooling and tests.
    /// </summary>
    /// <remarks>
    /// This is a walk, not an index: reaching element <c>i</c> visits the segments before it. A loop over every element
    /// should enumerate the segments instead.
    /// </remarks>
    public Chunks.SegmentElements<T> Elements => new(m_Chunks);
}

/// <summary>
/// The segments of one component type across the chunks a read-only query matched, walked straight from the chunks.
/// </summary>
/// <typeparam name="T">The component type.</typeparam>
public readonly struct ReadOnlyChunkSegments<T> where T : unmanaged
{
    private readonly Chunks m_Chunks;

    internal ReadOnlyChunkSegments(Chunks chunks) => m_Chunks = chunks;

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    public int Count => m_Chunks.SegmentCount;

    /// <summary>
    /// Gets the components of one segment, read-only.
    /// </summary>
    /// <param name="index">The segment index, in the order the query returns the chunks.</param>
    public ReadOnlySpan<T> this[int index] => m_Chunks.Segment<T>(index);

    /// <summary>
    /// Gets the number of elements across every segment, which costs one walk over the chunks.
    /// </summary>
    public int ElementCount => m_Chunks.ElementCount<T>();

    /// <summary>
    /// Walks the segments in the order the query returns the chunks.
    /// </summary>
    /// <returns>An enumerator over the segments.</returns>
    public Chunks.SegmentEnumerator<T> GetEnumerator() => new(m_Chunks);

    /// <summary>
    /// Walks the segments from one of them on, which is how a worker takes the part of the range it owns.
    /// </summary>
    /// <param name="start">The first segment to walk.</param>
    /// <returns>An enumerator positioned on <paramref name="start"/>.</returns>
    public Chunks.SegmentEnumerator<T> From(int start) => new Chunks.SegmentEnumerator<T>(m_Chunks, start);

    /// <summary>
    /// Gets the components as one sequence over every segment, which is a convenience for tooling and tests.
    /// </summary>
    public Chunks.SegmentElements<T> Elements => new(m_Chunks);
}

/// <summary>
/// The segment view a write query hands out, which is the half of <see cref="Chunks"/> that adds one.
/// </summary>
public partial struct Chunks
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
    public ChunkSegments<T> Segments<T>() where T : unmanaged
    {
        if (!m_Deferred)
        {
            MarkWritten();
        }

        return new ChunkSegments<T>(this);
    }

    /// <summary>
    /// Counts the segments the query matches and the change filter keeps.
    /// </summary>
    internal int SegmentCount
    {
        get
        {
            var count = 0;

            if (m_Archetypes == null)
            {
                return count;
            }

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
                        count++;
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
    internal int ElementCount<T>() where T : unmanaged
    {
        var count = 0;

        if (m_Archetypes == null)
        {
            return count;
        }

        for (var i = 0; i < m_Archetypes.Count; i++)
        {
            var archetype = m_Archetypes[i];
            if (!Matches(archetype))
            {
                continue;
            }

            var chunks = archetype.ChunkList;
            if (chunks.Count == 0)
            {
                continue;
            }

            var column = archetype.ResolveColumn<T>();

            for (var j = 0; j < chunks.Count; j++)
            {
                if (IsChanged(chunks[j]))
                {
                    count += chunks[j].GetAllAt<T>(column).Length;
                }
            }
        }

        return count;
    }

    internal readonly Span<T> Segment<T>(int index) where T : unmanaged
    {
        if (m_Archetypes == null)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var remaining = index;
        var unfiltered = m_ChangedSince == NO_CHANGE_FILTER;

        for (var i = 0; i < m_Archetypes.Count; i++)
        {
            var archetype = m_Archetypes[i];
            if (!Matches(archetype))
            {
                continue;
            }

            var chunks = archetype.ChunkList;

            if (unfiltered)
            {
                if (remaining < chunks.Count)
                {
                    return chunks[remaining].GetAllAt<T>(archetype.ResolveColumn<T>()).Span;
                }

                remaining -= chunks.Count;
                continue;
            }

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
        private readonly Chunks m_Chunks;

        internal SegmentElements(Chunks chunks) => m_Chunks = chunks;

        /// <summary>
        /// Gets the number of elements across every segment.
        /// </summary>
        public int Count => m_Chunks.ElementCount<T>();

        /// <summary>
        /// Gets one element by its index across the segments.
        /// </summary>
        /// <param name="index">The element index.</param>
        public ref T this[int index]
        {
            get
            {
                var remaining = index;
                var cursor = new SegmentEnumerator<T>(m_Chunks);

                while (cursor.MoveNext())
                {
                    var segment = cursor.Current;

                    if (remaining < segment.Length)
                    {
                        return ref segment[remaining];
                    }

                    remaining -= segment.Length;
                }

                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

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
            private Span<T> m_Current;
            private int m_Index;

            internal Enumerator(Chunks chunks)
            {
                m_Segments = new SegmentEnumerator<T>(chunks);
                m_Current = default;
                m_Index = 0;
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
                    m_Index = 0;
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
        private readonly Chunks m_Chunks;
        private int m_Archetype;
        private int m_Chunk;
        private int m_Column;
        private Span<T> m_Current;

        internal SegmentEnumerator(Chunks chunks)
        {
            m_Chunks = chunks;
            m_Archetype = 0;
            m_Chunk = -1;
            m_Column = -1;
            m_Current = default;
        }

        /// <summary>
        /// Starts the cursor on a segment rather than before the first one, so a worker can take a part of the range
        /// without being handed a list to index.
        /// </summary>
        /// <param name="chunks">The chunks the segments come from.</param>
        /// <param name="start">The first segment to walk.</param>
        internal SegmentEnumerator(Chunks chunks, int start)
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
            if (m_Chunks.m_Archetypes == null)
            {
                return false;
            }

            while (m_Archetype < m_Chunks.m_Archetypes.Count)
            {
                var archetype = m_Chunks.m_Archetypes[m_Archetype];

                // The filter and the column are resolved once per archetype: m_Chunk is -1 only while the cursor has
                // not entered one, and entering is the only thing that has to look at it.
                if (m_Chunk < 0)
                {
                    if (!m_Chunks.Matches(archetype))
                    {
                        m_Archetype++;
                        continue;
                    }

                    m_Column = archetype.ResolveColumn<T>();
                    m_Chunk = 0;
                }

                var chunks = archetype.ChunkList;

                for (; m_Chunk < chunks.Count; m_Chunk++)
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
                m_Chunk = -1;
                m_Column = -1;
            }

            return false;
        }
    }
}

/// <summary>
/// The segment view a read query hands out, which is the half of <see cref="ReadOnlyChunks"/> that adds one.
/// </summary>
public partial struct ReadOnlyChunks
{
    /// <summary>
    /// Gets the segments of <typeparamref name="T"/> without building a layout and without taking write access.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <returns>A read-only view over the segments of every chunk the query matched.</returns>
    public ReadOnlyChunkSegments<T> Segments<T>() where T : unmanaged => new(m_Chunks);
}