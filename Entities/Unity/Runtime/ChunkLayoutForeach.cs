using Gubbins.Enhance;
using Unity.Collections;

namespace Gubbins.Entities
{
    public delegate void NativeForeach(NativeArray<Entity> entity);

    public delegate void NativeForeach<T1>(NativeArray<Entity> entity, NativeArray<T1> arg1) where T1 : unmanaged;

    public delegate void NativeForeach<T1, T2>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2) where T1 : unmanaged where T2 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8, NativeArray<T9> arg9) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8, NativeArray<T9> arg9, NativeArray<T10> arg10) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8, NativeArray<T9> arg9, NativeArray<T10> arg10, NativeArray<T11> arg11) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8, NativeArray<T9> arg9, NativeArray<T10> arg10, NativeArray<T11> arg11, NativeArray<T12> arg12) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8, NativeArray<T9> arg9, NativeArray<T10> arg10, NativeArray<T11> arg11, NativeArray<T12> arg12, NativeArray<T13> arg13) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8, NativeArray<T9> arg9, NativeArray<T10> arg10, NativeArray<T11> arg11, NativeArray<T12> arg12, NativeArray<T13> arg13, NativeArray<T14> arg14) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8, NativeArray<T9> arg9, NativeArray<T10> arg10, NativeArray<T11> arg11, NativeArray<T12> arg12, NativeArray<T13> arg13, NativeArray<T14> arg14, NativeArray<T15> arg15) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged;

    public delegate void NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>(NativeArray<Entity> entity, NativeArray<T1> arg1, NativeArray<T2> arg2, NativeArray<T3> arg3, NativeArray<T4> arg4, NativeArray<T5> arg5, NativeArray<T6> arg6, NativeArray<T7> arg7, NativeArray<T8> arg8, NativeArray<T9> arg9, NativeArray<T10> arg10, NativeArray<T11> arg11, NativeArray<T12> arg12, NativeArray<T13> arg13, NativeArray<T14> arg14, NativeArray<T15> arg15, NativeArray<T16> arg16) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged;

    public static class ChunkLayoutForeachExtensions
    {
        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach(this ChunkLayout chunks, NativeForeach action)
        {
            var segments = chunks.Segments<Entity>();
            for (var i = 0; i < segments.Count; i++)
            {
                action(segments[0].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T>(this ChunkLayout chunks, NativeForeach<T> action) where T : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2>(this ChunkLayout chunks, NativeForeach<T1, T2> action) where T1 : unmanaged where T2 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3>(this ChunkLayout chunks, NativeForeach<T1, T2, T3> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8, T9>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            var segment9 = chunks.Segments<T9>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray(), segment9[9].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            var segment9 = chunks.Segments<T9>();
            var segment10 = chunks.Segments<T10>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray(), segment9[9].AsNativeArray(), segment10[10].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            var segment9 = chunks.Segments<T9>();
            var segment10 = chunks.Segments<T10>();
            var segment11 = chunks.Segments<T11>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray(), segment9[9].AsNativeArray(), segment10[10].AsNativeArray(), segment11[11].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            var segment9 = chunks.Segments<T9>();
            var segment10 = chunks.Segments<T10>();
            var segment11 = chunks.Segments<T11>();
            var segment12 = chunks.Segments<T12>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray(), segment9[9].AsNativeArray(), segment10[10].AsNativeArray(), segment11[11].AsNativeArray(), segment12[12].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            var segment9 = chunks.Segments<T9>();
            var segment10 = chunks.Segments<T10>();
            var segment11 = chunks.Segments<T11>();
            var segment12 = chunks.Segments<T12>();
            var segment13 = chunks.Segments<T13>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray(), segment9[9].AsNativeArray(), segment10[10].AsNativeArray(), segment11[11].AsNativeArray(), segment12[12].AsNativeArray(), segment13[13].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            var segment9 = chunks.Segments<T9>();
            var segment10 = chunks.Segments<T10>();
            var segment11 = chunks.Segments<T11>();
            var segment12 = chunks.Segments<T12>();
            var segment13 = chunks.Segments<T13>();
            var segment14 = chunks.Segments<T14>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray(), segment9[9].AsNativeArray(), segment10[10].AsNativeArray(), segment11[11].AsNativeArray(), segment12[12].AsNativeArray(), segment13[13].AsNativeArray(), segment14[14].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            var segment9 = chunks.Segments<T9>();
            var segment10 = chunks.Segments<T10>();
            var segment11 = chunks.Segments<T11>();
            var segment12 = chunks.Segments<T12>();
            var segment13 = chunks.Segments<T13>();
            var segment14 = chunks.Segments<T14>();
            var segment15 = chunks.Segments<T15>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray(), segment9[9].AsNativeArray(), segment10[10].AsNativeArray(), segment11[11].AsNativeArray(), segment12[12].AsNativeArray(), segment13[13].AsNativeArray(), segment14[14].AsNativeArray(), segment15[15].AsNativeArray());
            }
        }

        /// <summary>
        /// Iterates over each chunk in the collection and applies the specified action to it.
        /// </summary>
        /// <param name="action">The action to perform on each chunk.</param>
        public static void ForEach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16>(this ChunkLayout chunks, NativeForeach<T1, T2, T3, T4, T5, T6, T7, T8, T9, T10, T11, T12, T13, T14, T15, T16> action) where T1 : unmanaged where T2 : unmanaged where T3 : unmanaged where T4 : unmanaged where T5 : unmanaged where T6 : unmanaged where T7 : unmanaged where T8 : unmanaged where T9 : unmanaged where T10 : unmanaged where T11 : unmanaged where T12 : unmanaged where T13 : unmanaged where T14 : unmanaged where T15 : unmanaged where T16 : unmanaged
        {
            var segment0 = chunks.Segments<Entity>();
            var segment1 = chunks.Segments<T1>();
            var segment2 = chunks.Segments<T2>();
            var segment3 = chunks.Segments<T3>();
            var segment4 = chunks.Segments<T4>();
            var segment5 = chunks.Segments<T5>();
            var segment6 = chunks.Segments<T6>();
            var segment7 = chunks.Segments<T7>();
            var segment8 = chunks.Segments<T8>();
            var segment9 = chunks.Segments<T9>();
            var segment10 = chunks.Segments<T10>();
            var segment11 = chunks.Segments<T11>();
            var segment12 = chunks.Segments<T12>();
            var segment13 = chunks.Segments<T13>();
            var segment14 = chunks.Segments<T14>();
            var segment15 = chunks.Segments<T15>();
            var segment16 = chunks.Segments<T16>();
            for (var i = 0; i < segment0.Count; i++)
            {
                action(segment0[0].AsNativeArray(), segment1[1].AsNativeArray(), segment2[2].AsNativeArray(), segment3[3].AsNativeArray(), segment4[4].AsNativeArray(), segment5[5].AsNativeArray(), segment6[6].AsNativeArray(), segment7[7].AsNativeArray(), segment8[8].AsNativeArray(), segment9[9].AsNativeArray(), segment10[10].AsNativeArray(), segment11[11].AsNativeArray(), segment12[12].AsNativeArray(), segment13[13].AsNativeArray(), segment14[14].AsNativeArray(), segment15[15].AsNativeArray(), segment16[16].AsNativeArray());
            }
        }
    }
}