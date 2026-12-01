using System.Collections;
using System.Runtime.CompilerServices;
using Gubbins.Enhance;

namespace Gubbins.Entities;

readonly partial struct ChunkLayout
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T> Elements<T>() where T : unmanaged => new(this);

    public readonly struct ChunkElements<T>(ChunkLayout chunks) : IEnumerable<T> where T : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct EntitiesEnumerator(ChunkLayout chunks) : IEnumerator<T>
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public ref T Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => ref m_Chunks.Segment<T>(m_SegmentIndex)[m_EntityIndex];
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            T IEnumerator<T>.Current => Current;

            object IEnumerator.Current => Current;

            public void Dispose() { }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2> Elements<T1, T2>() where T1 : unmanaged where T2 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3> Elements<T1, T2, T3>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4> Elements<T1, T2, T3, T4>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5> Elements<T1, T2, T3, T4, T5>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6> Elements<T1, T2, T3, T4, T5, T6>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7> Elements<T1, T2, T3, T4, T5, T6, T7>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8> Elements<T1, T2, T3, T4, T5, T6, T7, T8>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T13>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T13>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T14>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T13>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T14>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T15>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>(ChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ChunkLayout m_Chunks = chunks;

            public RefTuple<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => new(ref m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T13>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T14>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T15>(m_SegmentIndex)[m_EntityIndex], ref m_Chunks.Segment<T16>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }

}

readonly partial struct ReadOnlyChunkLayout
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T> Elements<T>() where T : unmanaged => new(this);

    public readonly struct ChunkElements<T>(ReadOnlyChunkLayout chunks) : IEnumerable<T> where T : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks) : IEnumerator<T>
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public T Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get =>  m_Chunks.Segment<T>(m_SegmentIndex)[m_EntityIndex];
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            T IEnumerator<T>.Current => Current;

            object IEnumerator.Current => Current;

            public void Dispose() { }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2> Elements<T1, T2>() where T1 : unmanaged where T2 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3> Elements<T1, T2, T3>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4> Elements<T1, T2, T3, T4>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5> Elements<T1, T2, T3, T4, T5>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6> Elements<T1, T2, T3, T4, T5, T6>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7> Elements<T1, T2, T3, T4, T5, T6, T7>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8> Elements<T1, T2, T3, T4, T5, T6, T7, T8>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8, T9) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T13>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T13>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T14>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T13>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T14>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T15>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }


    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> Elements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>() where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged => new(this);
    public readonly struct ChunkElements<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>(ReadOnlyChunkLayout chunks) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged
    {
        public EntitiesEnumerator GetEnumerator() => new(chunks);

        public struct EntitiesEnumerator(ReadOnlyChunkLayout chunks)
        {
            private          int    m_SegmentIndex;
            private          int    m_EntityIndex;
            private readonly ReadOnlyChunkLayout m_Chunks = chunks;

            public (T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16) Current
            {
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                get => (m_Chunks.Segment<T1>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T2>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T3>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T4>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T5>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T6>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T7>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T8>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T9>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T10>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T11>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T12>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T13>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T14>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T15>(m_SegmentIndex)[m_EntityIndex], m_Chunks.Segment<T16>(m_SegmentIndex)[m_EntityIndex]);
            }

            public bool MoveNext()
            {
                if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                {
                    return false;
                }

                m_EntityIndex++;
                if (m_EntityIndex >= m_Chunks.Segment<T1>(m_SegmentIndex).Length)
                {
                    m_SegmentIndex++;
                    m_EntityIndex = 0;
                    if (m_SegmentIndex >= m_Chunks.Segments<T1>().Count)
                    {
                        return false;
                    }
                }

                return true;
            }

            public void Reset()
            {
                m_SegmentIndex = 0;
                m_EntityIndex  = -1;
            }

            public void Dispose() { }
        }
    }

}