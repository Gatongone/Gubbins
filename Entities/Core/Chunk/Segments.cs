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
/// The view is walked, not indexed: enumerating resolves the column once per archetype and visits each chunk once, and a
/// caller that has to split the segments across workers starts its own cursor at the segment it owns with
/// <see cref="From"/>.
/// </para>
/// </remarks>
/// <typeparam name="T">The component type.</typeparam>
public readonly struct ChunkSegments<T> where T : unmanaged
{
    private readonly ChunkLayout m_Chunks;

    internal ChunkSegments(ChunkLayout chunks)
    {
        m_Chunks = chunks;
        Count = chunks.SegmentCount;
    }

    /// <summary>
    /// Gets one segment by its index in the order the query returns the chunks.
    /// </summary>
    /// <param name="index">The segment index.</param>
    /// <exception cref="ArgumentOutOfRangeException">The index is not a segment of this view.</exception>
    public Span<T> this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => m_Chunks.Segment<T>(index);
    }

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    /// <remarks>
    /// The count is taken once, when the view is made, so reading it in the condition of a loop costs nothing. It is the
    /// number of chunks the query matched when the view was made, which is the number of segments the view walks.
    /// </remarks>
    public readonly int Count;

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
    /// It is walked, not indexed: a loop enumerates it, and reaching an element by position is a walk of its own.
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

    internal ReadOnlyChunkSegments(ChunkLayout chunks)
    {
        m_Chunks = chunks;
        Count = chunks.SegmentCount;
    }

    /// <summary>
    /// Gets one segment by its index in the order the query returns the chunks.
    /// </summary>
    /// <param name="index">The segment index.</param>
    /// <exception cref="ArgumentOutOfRangeException">The index is not a segment of this view.</exception>
    public ReadOnlySpan<T> this[int index]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => m_Chunks.Segment<T>(index);
    }

    /// <summary>
    /// Gets the number of segments, which is one per chunk the query matched and the change filter kept.
    /// </summary>
    /// <remarks>The count is taken once, when the view is made, so reading it in a loop costs nothing.</remarks>
    public readonly int Count;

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
    public ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T> GetEnumerator() => new(m_Chunks);

    /// <summary>
    /// Walks the segments from one of them on, which is how a worker takes the part of the range it owns.
    /// </summary>
    /// <param name="start">The first segment to walk.</param>
    /// <returns>An enumerator positioned on <paramref name="start"/>.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T> From(int start) => new(m_Chunks, start);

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
    /// This is a write access: taking the view marks the chunks it hands out as written, at one version for the whole set.
    /// A <see cref="Deferred"/> query leaves them unmarked, for a caller that reports the write itself once it lands.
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
    /// Resolves one segment by its index in the order the query returns the chunks.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <param name="index">The segment index.</param>
    /// <returns>The segment, as the span of the column it belongs to.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The index is not a segment of this layout.</exception>
    internal Span<T> Segment<T>(int index) where T : unmanaged
    {
        if ((uint)index >= (uint)m_Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        var archetypes = m_Snapshot.Archetypes;

        if (m_ChangedSince == NO_CHANGE_FILTER)
        {
            var prefix = m_Snapshot.Prefix;
            var low = 0;
            var high = archetypes.Count - 1;

            while (low < high)
            {
                var middle = (low + high) >> 1;

                if (prefix[middle + 1] <= index)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            var matched = archetypes[low];

            return matched.ChunkList[index - prefix[low]].GetAllAt<T>(matched.ResolveColumn<T>()).Span;
        }

        var counts = m_Snapshot.Counts;
        var remaining = index;

        for (var i = 0; i < archetypes.Count; i++)
        {
            var chunks = archetypes[i].ChunkList;
            var limit = counts[i];
            var column = -1;

            for (var j = 0; j < limit; j++)
            {
                if (!IsChanged(chunks[j]))
                {
                    continue;
                }

                if (remaining == 0)
                {
                    if (column < 0)
                    {
                        column = archetypes[i].ResolveColumn<T>();
                    }

                    return chunks[j].GetAllAt<T>(column).Span;
                }

                remaining--;
            }
        }

        throw new ArgumentOutOfRangeException(nameof(index));
    }

    /// <summary>
    /// The components of one type as one sequence over every segment, walked by element rather than by segment.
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
            private Span<T> m_Current;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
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
        private readonly ChunkLayout m_Chunks;
        private int m_Archetype;
        private int m_Chunk;
        private int m_Column;
        private Span<T> m_Current;

        internal SegmentEnumerator(ChunkLayout chunks)
        {
            m_Chunks = chunks;
            m_Archetype = 0;
            m_Chunk = -1;
            m_Column = -1;
            m_Current = default;
        }

        /// <summary>
        /// Starts the cursor on a segment rather than before the first one, so a worker can take a part of the range
        /// without being handed a list to walk.
        /// </summary>
        /// <param name="chunks">The chunks the segments come from.</param>
        /// <param name="start">The first segment to walk.</param>
        internal SegmentEnumerator(ChunkLayout chunks, int start)
        {
            this = new SegmentEnumerator<T>(chunks);

            if (start <= 0)
            {
                return;
            }

            // A filtered layout counts its segments differently from the chunks the snapshot took, so which chunk a
            // segment index lands in has to be walked; and an index past the end has nothing to land in.
            if (chunks.m_ChangedSince != ChunkLayout.NO_CHANGE_FILTER)
            {
                for (var skipped = 0; skipped < start; skipped++)
                {
                    if (!MoveNext())
                    {
                        return;
                    }
                }

                return;
            }

            if (start >= chunks.SegmentCount)
            {
                m_Archetype = chunks.Matched.Count;
                return;
            }

            var prefix = chunks.Prefix;
            var low = 0;
            var high = chunks.Matched.Count - 1;

            while (low < high)
            {
                var middle = (low + high) >> 1;

                if (prefix[middle + 1] <= start)
                {
                    low = middle + 1;
                }
                else
                {
                    high = middle;
                }
            }

            m_Archetype = low;
            m_Chunk = start - prefix[low];
            m_Column = chunks.Matched[low].ResolveColumn<T>();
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
                    m_Chunk = 0;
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
                m_Chunk = -1;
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
    /// Walks the segments of <typeparamref name="T"/> of a read-only query, holding a cursor rather than a list.
    /// </summary>
    /// <remarks>
    /// It is the write side's cursor handed out narrowed, so a read-only query's walk cannot write the chunk it reads
    /// while the two halves keep one implementation of where the next segment is.
    /// </remarks>
    /// <typeparam name="T">The component type.</typeparam>
    public ref struct ReadOnlySegmentEnumerator<T> where T : unmanaged
    {
        private ChunkLayout.SegmentEnumerator<T> m_Segments;

        internal ReadOnlySegmentEnumerator(ChunkLayout chunks) => m_Segments = new(chunks);

        internal ReadOnlySegmentEnumerator(ChunkLayout chunks, int start) => m_Segments = new(chunks, start);

        /// <summary>
        /// Gets the segment the cursor is on.
        /// </summary>
        public readonly ReadOnlySpan<T> Current => m_Segments.Current;

        /// <summary>
        /// Advances the cursor to the next segment.
        /// </summary>
        /// <returns><see langword="true"/> while there is a segment left.</returns>
        public bool MoveNext() => m_Segments.MoveNext();
    }

    /// <summary>
    /// The components of one type as one read-only sequence over every segment, walked by element rather than by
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
            private ReadOnlySegmentEnumerator<T> m_Segments;
            private ReadOnlySpan<T> m_Current;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments = new ReadOnlySegmentEnumerator<T>(chunks.m_Chunks);
                m_Current = default;
                m_Index = 0;
            }

            /// <summary>
            /// Gets the element the cursor is on.
            /// </summary>
            public readonly ref readonly T Current => ref m_Current[m_Index - 1];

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
}