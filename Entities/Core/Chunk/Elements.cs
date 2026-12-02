using System.Runtime.CompilerServices;
using Gubbins.Enhance;

namespace Gubbins.Entities;

readonly partial struct ChunkLayout
{
    /// <summary>
    /// Gets the components of <typeparamref name="T"/> as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T> Elements<T>() where T : unmanaged => new(this);

    /// <summary>
    /// The components of <typeparamref name="T"/> as one sequence over every segment, walked by holding the segment the
    /// cursor is on rather than by resolving it again for each element.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    public readonly struct ChunkElements<T> where T : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segment it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T> m_Segments;
            private Span<T> m_Span;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments = chunks.Segments<T>().GetEnumerator();
                m_Span = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the element the cursor is on.
            /// </summary>
            public ref T Current => ref m_Span[m_Index];

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span.Length)
                {
                    return true;
                }

                if (!m_Segments.MoveNext())
                {
                    return false;
                }

                m_Span = m_Segments.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2> Elements<T1, T2>() where T1 : unmanaged where T2 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2> where T1 : unmanaged where T2 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3> Elements<T1, T2, T3>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4> Elements<T1, T2, T3, T4>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5> Elements<T1, T2, T3, T4, T5>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6> Elements<T1, T2, T3, T4, T5, T6>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7> Elements<T1, T2, T3, T4, T5, T6, T7>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8> Elements<T1, T2, T3, T4, T5, T6, T7, T8>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private ChunkLayout.SegmentEnumerator<T9> m_Segments9;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private Span<T9> m_Span9;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index], ref m_Span9[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private ChunkLayout.SegmentEnumerator<T9> m_Segments9;
            private ChunkLayout.SegmentEnumerator<T10> m_Segments10;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private Span<T9> m_Span9;
            private Span<T10> m_Span10;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index], ref m_Span9[m_Index], ref m_Span10[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private ChunkLayout.SegmentEnumerator<T9> m_Segments9;
            private ChunkLayout.SegmentEnumerator<T10> m_Segments10;
            private ChunkLayout.SegmentEnumerator<T11> m_Segments11;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private Span<T9> m_Span9;
            private Span<T10> m_Span10;
            private Span<T11> m_Span11;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index], ref m_Span9[m_Index], ref m_Span10[m_Index], ref m_Span11[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private ChunkLayout.SegmentEnumerator<T9> m_Segments9;
            private ChunkLayout.SegmentEnumerator<T10> m_Segments10;
            private ChunkLayout.SegmentEnumerator<T11> m_Segments11;
            private ChunkLayout.SegmentEnumerator<T12> m_Segments12;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private Span<T9> m_Span9;
            private Span<T10> m_Span10;
            private Span<T11> m_Span11;
            private Span<T12> m_Span12;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index], ref m_Span9[m_Index], ref m_Span10[m_Index], ref m_Span11[m_Index], ref m_Span12[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private ChunkLayout.SegmentEnumerator<T9> m_Segments9;
            private ChunkLayout.SegmentEnumerator<T10> m_Segments10;
            private ChunkLayout.SegmentEnumerator<T11> m_Segments11;
            private ChunkLayout.SegmentEnumerator<T12> m_Segments12;
            private ChunkLayout.SegmentEnumerator<T13> m_Segments13;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private Span<T9> m_Span9;
            private Span<T10> m_Span10;
            private Span<T11> m_Span11;
            private Span<T12> m_Span12;
            private Span<T13> m_Span13;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Segments13 = chunks.Segments<T13>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Span13 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index], ref m_Span9[m_Index], ref m_Span10[m_Index], ref m_Span11[m_Index], ref m_Span12[m_Index], ref m_Span13[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }
                if (!m_Segments13.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Span13 = m_Segments13.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private ChunkLayout.SegmentEnumerator<T9> m_Segments9;
            private ChunkLayout.SegmentEnumerator<T10> m_Segments10;
            private ChunkLayout.SegmentEnumerator<T11> m_Segments11;
            private ChunkLayout.SegmentEnumerator<T12> m_Segments12;
            private ChunkLayout.SegmentEnumerator<T13> m_Segments13;
            private ChunkLayout.SegmentEnumerator<T14> m_Segments14;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private Span<T9> m_Span9;
            private Span<T10> m_Span10;
            private Span<T11> m_Span11;
            private Span<T12> m_Span12;
            private Span<T13> m_Span13;
            private Span<T14> m_Span14;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Segments13 = chunks.Segments<T13>().GetEnumerator();
                m_Segments14 = chunks.Segments<T14>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Span13 = default;
                m_Span14 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index], ref m_Span9[m_Index], ref m_Span10[m_Index], ref m_Span11[m_Index], ref m_Span12[m_Index], ref m_Span13[m_Index], ref m_Span14[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }
                if (!m_Segments13.MoveNext())
                {
                    return false;
                }
                if (!m_Segments14.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Span13 = m_Segments13.Current;
                m_Span14 = m_Segments14.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <typeparam name="T15">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <typeparam name="T15">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private ChunkLayout.SegmentEnumerator<T9> m_Segments9;
            private ChunkLayout.SegmentEnumerator<T10> m_Segments10;
            private ChunkLayout.SegmentEnumerator<T11> m_Segments11;
            private ChunkLayout.SegmentEnumerator<T12> m_Segments12;
            private ChunkLayout.SegmentEnumerator<T13> m_Segments13;
            private ChunkLayout.SegmentEnumerator<T14> m_Segments14;
            private ChunkLayout.SegmentEnumerator<T15> m_Segments15;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private Span<T9> m_Span9;
            private Span<T10> m_Span10;
            private Span<T11> m_Span11;
            private Span<T12> m_Span12;
            private Span<T13> m_Span13;
            private Span<T14> m_Span14;
            private Span<T15> m_Span15;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Segments13 = chunks.Segments<T13>().GetEnumerator();
                m_Segments14 = chunks.Segments<T14>().GetEnumerator();
                m_Segments15 = chunks.Segments<T15>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Span13 = default;
                m_Span14 = default;
                m_Span15 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index], ref m_Span9[m_Index], ref m_Span10[m_Index], ref m_Span11[m_Index], ref m_Span12[m_Index], ref m_Span13[m_Index], ref m_Span14[m_Index], ref m_Span15[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }
                if (!m_Segments13.MoveNext())
                {
                    return false;
                }
                if (!m_Segments14.MoveNext())
                {
                    return false;
                }
                if (!m_Segments15.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Span13 = m_Segments13.Current;
                m_Span14 = m_Segments14.Current;
                m_Span15 = m_Segments15.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <typeparam name="T15">A component type.</typeparam>
    /// <typeparam name="T16">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one sequence over every segment, walked by holding the segments the cursor is
    /// on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <typeparam name="T15">A component type.</typeparam>
    /// <typeparam name="T16">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged
    {
        private readonly ChunkLayout m_Chunks;

        internal ChunkElements(ChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ChunkLayout.SegmentEnumerator<T1> m_Segments1;
            private ChunkLayout.SegmentEnumerator<T2> m_Segments2;
            private ChunkLayout.SegmentEnumerator<T3> m_Segments3;
            private ChunkLayout.SegmentEnumerator<T4> m_Segments4;
            private ChunkLayout.SegmentEnumerator<T5> m_Segments5;
            private ChunkLayout.SegmentEnumerator<T6> m_Segments6;
            private ChunkLayout.SegmentEnumerator<T7> m_Segments7;
            private ChunkLayout.SegmentEnumerator<T8> m_Segments8;
            private ChunkLayout.SegmentEnumerator<T9> m_Segments9;
            private ChunkLayout.SegmentEnumerator<T10> m_Segments10;
            private ChunkLayout.SegmentEnumerator<T11> m_Segments11;
            private ChunkLayout.SegmentEnumerator<T12> m_Segments12;
            private ChunkLayout.SegmentEnumerator<T13> m_Segments13;
            private ChunkLayout.SegmentEnumerator<T14> m_Segments14;
            private ChunkLayout.SegmentEnumerator<T15> m_Segments15;
            private ChunkLayout.SegmentEnumerator<T16> m_Segments16;
            private Span<T1> m_Span1;
            private Span<T2> m_Span2;
            private Span<T3> m_Span3;
            private Span<T4> m_Span4;
            private Span<T5> m_Span5;
            private Span<T6> m_Span6;
            private Span<T7> m_Span7;
            private Span<T8> m_Span8;
            private Span<T9> m_Span9;
            private Span<T10> m_Span10;
            private Span<T11> m_Span11;
            private Span<T12> m_Span12;
            private Span<T13> m_Span13;
            private Span<T14> m_Span14;
            private Span<T15> m_Span15;
            private Span<T16> m_Span16;
            private int m_Index;

            internal Enumerator(ChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Segments13 = chunks.Segments<T13>().GetEnumerator();
                m_Segments14 = chunks.Segments<T14>().GetEnumerator();
                m_Segments15 = chunks.Segments<T15>().GetEnumerator();
                m_Segments16 = chunks.Segments<T16>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Span13 = default;
                m_Span14 = default;
                m_Span15 = default;
                m_Span16 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> Current => new(ref m_Span1[m_Index], ref m_Span2[m_Index], ref m_Span3[m_Index], ref m_Span4[m_Index], ref m_Span5[m_Index], ref m_Span6[m_Index], ref m_Span7[m_Index], ref m_Span8[m_Index], ref m_Span9[m_Index], ref m_Span10[m_Index], ref m_Span11[m_Index], ref m_Span12[m_Index], ref m_Span13[m_Index], ref m_Span14[m_Index], ref m_Span15[m_Index], ref m_Span16[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }
                if (!m_Segments13.MoveNext())
                {
                    return false;
                }
                if (!m_Segments14.MoveNext())
                {
                    return false;
                }
                if (!m_Segments15.MoveNext())
                {
                    return false;
                }
                if (!m_Segments16.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Span13 = m_Segments13.Current;
                m_Span14 = m_Segments14.Current;
                m_Span15 = m_Segments15.Current;
                m_Span16 = m_Segments16.Current;
                m_Index = 0;

                return true;
            }
        }
    }
}

readonly partial struct ReadOnlyChunkLayout
{
    /// <summary>
    /// Gets the components of <typeparamref name="T"/> as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T> Elements<T>() where T : unmanaged => new(this);

    /// <summary>
    /// The components of <typeparamref name="T"/> as one read-only sequence over every segment, walked by holding the
    /// segment the cursor is on rather than by resolving it again for each element.
    /// </summary>
    /// <typeparam name="T">The component type.</typeparam>
    public readonly struct ChunkElements<T> where T : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segment it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T> m_Segments;
            private ReadOnlySpan<T> m_Span;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments = chunks.Segments<T>().GetEnumerator();
                m_Span = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the element the cursor is on.
            /// </summary>
            public T Current => m_Span[m_Index];

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span.Length)
                {
                    return true;
                }

                if (!m_Segments.MoveNext())
                {
                    return false;
                }

                m_Span = m_Segments.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2> Elements<T1, T2>() where T1 : unmanaged where T2 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2> where T1 : unmanaged where T2 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2) Current => (m_Span1[m_Index], m_Span2[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3> Elements<T1, T2, T3>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4> Elements<T1, T2, T3, T4>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5> Elements<T1, T2, T3, T4, T5>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6> Elements<T1, T2, T3, T4, T5, T6>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7> Elements<T1, T2, T3, T4, T5, T6, T7>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8> Elements<T1, T2, T3, T4, T5, T6, T7, T8>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T9> m_Segments9;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private ReadOnlySpan<T9> m_Span9;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8, T9) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index], m_Span9[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T9> m_Segments9;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T10> m_Segments10;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private ReadOnlySpan<T9> m_Span9;
            private ReadOnlySpan<T10> m_Span10;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index], m_Span9[m_Index], m_Span10[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T9> m_Segments9;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T10> m_Segments10;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T11> m_Segments11;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private ReadOnlySpan<T9> m_Span9;
            private ReadOnlySpan<T10> m_Span10;
            private ReadOnlySpan<T11> m_Span11;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index], m_Span9[m_Index], m_Span10[m_Index], m_Span11[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T9> m_Segments9;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T10> m_Segments10;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T11> m_Segments11;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T12> m_Segments12;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private ReadOnlySpan<T9> m_Span9;
            private ReadOnlySpan<T10> m_Span10;
            private ReadOnlySpan<T11> m_Span11;
            private ReadOnlySpan<T12> m_Span12;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index], m_Span9[m_Index], m_Span10[m_Index], m_Span11[m_Index], m_Span12[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T9> m_Segments9;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T10> m_Segments10;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T11> m_Segments11;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T12> m_Segments12;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T13> m_Segments13;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private ReadOnlySpan<T9> m_Span9;
            private ReadOnlySpan<T10> m_Span10;
            private ReadOnlySpan<T11> m_Span11;
            private ReadOnlySpan<T12> m_Span12;
            private ReadOnlySpan<T13> m_Span13;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Segments13 = chunks.Segments<T13>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Span13 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index], m_Span9[m_Index], m_Span10[m_Index], m_Span11[m_Index], m_Span12[m_Index], m_Span13[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }
                if (!m_Segments13.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Span13 = m_Segments13.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T9> m_Segments9;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T10> m_Segments10;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T11> m_Segments11;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T12> m_Segments12;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T13> m_Segments13;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T14> m_Segments14;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private ReadOnlySpan<T9> m_Span9;
            private ReadOnlySpan<T10> m_Span10;
            private ReadOnlySpan<T11> m_Span11;
            private ReadOnlySpan<T12> m_Span12;
            private ReadOnlySpan<T13> m_Span13;
            private ReadOnlySpan<T14> m_Span14;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Segments13 = chunks.Segments<T13>().GetEnumerator();
                m_Segments14 = chunks.Segments<T14>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Span13 = default;
                m_Span14 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index], m_Span9[m_Index], m_Span10[m_Index], m_Span11[m_Index], m_Span12[m_Index], m_Span13[m_Index], m_Span14[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }
                if (!m_Segments13.MoveNext())
                {
                    return false;
                }
                if (!m_Segments14.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Span13 = m_Segments13.Current;
                m_Span14 = m_Segments14.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <typeparam name="T15">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <typeparam name="T15">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T9> m_Segments9;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T10> m_Segments10;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T11> m_Segments11;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T12> m_Segments12;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T13> m_Segments13;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T14> m_Segments14;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T15> m_Segments15;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private ReadOnlySpan<T9> m_Span9;
            private ReadOnlySpan<T10> m_Span10;
            private ReadOnlySpan<T11> m_Span11;
            private ReadOnlySpan<T12> m_Span12;
            private ReadOnlySpan<T13> m_Span13;
            private ReadOnlySpan<T14> m_Span14;
            private ReadOnlySpan<T15> m_Span15;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Segments13 = chunks.Segments<T13>().GetEnumerator();
                m_Segments14 = chunks.Segments<T14>().GetEnumerator();
                m_Segments15 = chunks.Segments<T15>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Span13 = default;
                m_Span14 = default;
                m_Span15 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index], m_Span9[m_Index], m_Span10[m_Index], m_Span11[m_Index], m_Span12[m_Index], m_Span13[m_Index], m_Span14[m_Index], m_Span15[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }
                if (!m_Segments13.MoveNext())
                {
                    return false;
                }
                if (!m_Segments14.MoveNext())
                {
                    return false;
                }
                if (!m_Segments15.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Span13 = m_Segments13.Current;
                m_Span14 = m_Segments14.Current;
                m_Span15 = m_Segments15.Current;
                m_Index = 0;

                return true;
            }
        }
    }
    /// <summary>
    /// Gets the components of several types as one read-only sequence over every segment.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <typeparam name="T15">A component type.</typeparam>
    /// <typeparam name="T16">A component type.</typeparam>
    /// <returns>The sequence.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged => new(this);

    /// <summary>
    /// The components of several types as one read-only sequence over every segment, walked by holding the segments the
    /// cursor is on rather than by resolving them again for each element.
    /// </summary>
    /// <typeparam name="T1">A component type.</typeparam>
    /// <typeparam name="T2">A component type.</typeparam>
    /// <typeparam name="T3">A component type.</typeparam>
    /// <typeparam name="T4">A component type.</typeparam>
    /// <typeparam name="T5">A component type.</typeparam>
    /// <typeparam name="T6">A component type.</typeparam>
    /// <typeparam name="T7">A component type.</typeparam>
    /// <typeparam name="T8">A component type.</typeparam>
    /// <typeparam name="T9">A component type.</typeparam>
    /// <typeparam name="T10">A component type.</typeparam>
    /// <typeparam name="T11">A component type.</typeparam>
    /// <typeparam name="T12">A component type.</typeparam>
    /// <typeparam name="T13">A component type.</typeparam>
    /// <typeparam name="T14">A component type.</typeparam>
    /// <typeparam name="T15">A component type.</typeparam>
    /// <typeparam name="T16">A component type.</typeparam>
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged
    {
        private readonly ReadOnlyChunkLayout m_Chunks;

        internal ChunkElements(ReadOnlyChunkLayout chunks) => m_Chunks = chunks;

        /// <summary>
        /// Walks every element, segment by segment.
        /// </summary>
        /// <returns>An enumerator over the elements.</returns>
        public Enumerator GetEnumerator() => new(m_Chunks);

        /// <summary>
        /// Walks every element of the sequence, holding the segments it is in.
        /// </summary>
        public ref struct Enumerator
        {
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T1> m_Segments1;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T2> m_Segments2;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T3> m_Segments3;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T4> m_Segments4;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T5> m_Segments5;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T6> m_Segments6;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T7> m_Segments7;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T8> m_Segments8;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T9> m_Segments9;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T10> m_Segments10;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T11> m_Segments11;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T12> m_Segments12;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T13> m_Segments13;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T14> m_Segments14;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T15> m_Segments15;
            private ReadOnlyChunkLayout.ReadOnlySegmentEnumerator<T16> m_Segments16;
            private ReadOnlySpan<T1> m_Span1;
            private ReadOnlySpan<T2> m_Span2;
            private ReadOnlySpan<T3> m_Span3;
            private ReadOnlySpan<T4> m_Span4;
            private ReadOnlySpan<T5> m_Span5;
            private ReadOnlySpan<T6> m_Span6;
            private ReadOnlySpan<T7> m_Span7;
            private ReadOnlySpan<T8> m_Span8;
            private ReadOnlySpan<T9> m_Span9;
            private ReadOnlySpan<T10> m_Span10;
            private ReadOnlySpan<T11> m_Span11;
            private ReadOnlySpan<T12> m_Span12;
            private ReadOnlySpan<T13> m_Span13;
            private ReadOnlySpan<T14> m_Span14;
            private ReadOnlySpan<T15> m_Span15;
            private ReadOnlySpan<T16> m_Span16;
            private int m_Index;

            internal Enumerator(ReadOnlyChunkLayout chunks)
            {
                m_Segments1 = chunks.Segments<T1>().GetEnumerator();
                m_Segments2 = chunks.Segments<T2>().GetEnumerator();
                m_Segments3 = chunks.Segments<T3>().GetEnumerator();
                m_Segments4 = chunks.Segments<T4>().GetEnumerator();
                m_Segments5 = chunks.Segments<T5>().GetEnumerator();
                m_Segments6 = chunks.Segments<T6>().GetEnumerator();
                m_Segments7 = chunks.Segments<T7>().GetEnumerator();
                m_Segments8 = chunks.Segments<T8>().GetEnumerator();
                m_Segments9 = chunks.Segments<T9>().GetEnumerator();
                m_Segments10 = chunks.Segments<T10>().GetEnumerator();
                m_Segments11 = chunks.Segments<T11>().GetEnumerator();
                m_Segments12 = chunks.Segments<T12>().GetEnumerator();
                m_Segments13 = chunks.Segments<T13>().GetEnumerator();
                m_Segments14 = chunks.Segments<T14>().GetEnumerator();
                m_Segments15 = chunks.Segments<T15>().GetEnumerator();
                m_Segments16 = chunks.Segments<T16>().GetEnumerator();
                m_Span1 = default;
                m_Span2 = default;
                m_Span3 = default;
                m_Span4 = default;
                m_Span5 = default;
                m_Span6 = default;
                m_Span7 = default;
                m_Span8 = default;
                m_Span9 = default;
                m_Span10 = default;
                m_Span11 = default;
                m_Span12 = default;
                m_Span13 = default;
                m_Span14 = default;
                m_Span15 = default;
                m_Span16 = default;
                m_Index = -1;
            }

            /// <summary>
            /// Gets the elements the cursor is on.
            /// </summary>
            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16) Current => (m_Span1[m_Index], m_Span2[m_Index], m_Span3[m_Index], m_Span4[m_Index], m_Span5[m_Index], m_Span6[m_Index], m_Span7[m_Index], m_Span8[m_Index], m_Span9[m_Index], m_Span10[m_Index], m_Span11[m_Index], m_Span12[m_Index], m_Span13[m_Index], m_Span14[m_Index], m_Span15[m_Index], m_Span16[m_Index]);

            /// <summary>
            /// Advances the cursor to the next element.
            /// </summary>
            /// <returns><see langword="true"/> while there is an element left.</returns>
            public bool MoveNext()
            {
                if (++m_Index < m_Span1.Length)
                {
                    return true;
                }

                if (!m_Segments1.MoveNext())
                {
                    return false;
                }
                if (!m_Segments2.MoveNext())
                {
                    return false;
                }
                if (!m_Segments3.MoveNext())
                {
                    return false;
                }
                if (!m_Segments4.MoveNext())
                {
                    return false;
                }
                if (!m_Segments5.MoveNext())
                {
                    return false;
                }
                if (!m_Segments6.MoveNext())
                {
                    return false;
                }
                if (!m_Segments7.MoveNext())
                {
                    return false;
                }
                if (!m_Segments8.MoveNext())
                {
                    return false;
                }
                if (!m_Segments9.MoveNext())
                {
                    return false;
                }
                if (!m_Segments10.MoveNext())
                {
                    return false;
                }
                if (!m_Segments11.MoveNext())
                {
                    return false;
                }
                if (!m_Segments12.MoveNext())
                {
                    return false;
                }
                if (!m_Segments13.MoveNext())
                {
                    return false;
                }
                if (!m_Segments14.MoveNext())
                {
                    return false;
                }
                if (!m_Segments15.MoveNext())
                {
                    return false;
                }
                if (!m_Segments16.MoveNext())
                {
                    return false;
                }

                m_Span1 = m_Segments1.Current;
                m_Span2 = m_Segments2.Current;
                m_Span3 = m_Segments3.Current;
                m_Span4 = m_Segments4.Current;
                m_Span5 = m_Segments5.Current;
                m_Span6 = m_Segments6.Current;
                m_Span7 = m_Segments7.Current;
                m_Span8 = m_Segments8.Current;
                m_Span9 = m_Segments9.Current;
                m_Span10 = m_Segments10.Current;
                m_Span11 = m_Segments11.Current;
                m_Span12 = m_Segments12.Current;
                m_Span13 = m_Segments13.Current;
                m_Span14 = m_Segments14.Current;
                m_Span15 = m_Segments15.Current;
                m_Span16 = m_Segments16.Current;
                m_Index = 0;

                return true;
            }
        }
    }
}