using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace Gubbins.Span;

/// <summary>
/// Runs a body over contiguous chunks of an element range on the worker pool.
/// </summary>
/// <remarks>
/// This is the partitioning primitive the whole library shares. It is deliberately not tied to any operation: a
/// caller that owns a whole range splits it here and calls an operation on each slice, which is why the operations
/// themselves no longer carry a parallel variant.
/// </remarks>
internal static class ParallelSimdExecutor
{
    private readonly struct ChunkActionState(Action<int, int> body)
    {
        public readonly Action<int, int> Body = body;
    }

    private sealed class ChunkWorker<TState>
    {
        private int                       m_Length;
        private int                       m_ChunkSize;
        private TState                    m_State = default!;
        private Action<int, int, TState>? m_Body;

        private static readonly ConcurrentQueue<ChunkWorker<TState>> pool = new();

        public readonly Action<int> ExecuteAction;

        private ChunkWorker()
        {
            ExecuteAction = Execute;
        }

        public static ChunkWorker<TState> Rent(int length, int chunkSize, TState state, Action<int, int, TState> body)
        {
            if (!pool.TryDequeue(out var worker))
            {
                worker = new ChunkWorker<TState>();
            }

            worker.Initialize(length, chunkSize, state, body);
            return worker;
        }

        public static void Return(ChunkWorker<TState> worker)
        {
            worker.m_Length    = 0;
            worker.m_ChunkSize = 0;
            worker.m_State     = default!;
            worker.m_Body      = null;
            pool.Enqueue(worker);
        }

        private void Initialize(int length, int chunkSize, TState state, Action<int, int, TState> body)
        {
            m_Length    = length;
            m_ChunkSize = chunkSize;
            m_State     = state;
            m_Body      = body;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Execute(int worker)
        {
            var start = worker * m_ChunkSize;
            if (start >= m_Length)
            {
                return;
            }

            var end = Math.Min(start + m_ChunkSize, m_Length);
            m_Body!(start, end - start, m_State);
        }
    }

    public static void ParallelChunks(int length, Action<int, int> body) =>
        ParallelChunks(length, new ChunkActionState(body), static (start, len, state) => state.Body(start, len));

    /// <summary>
    /// Minimum number of elements each worker must own before spawning it is worth the wake-up cost.
    /// The worker count is derived from the work length, so a short span runs inline and a long span scales up
    /// to the number of pool threads instead of always waking every worker.
    /// </summary>
    private const int MIN_ELEMENTS_PER_WORKER = 32_768;

    public static void ParallelChunks<TState>(int length, TState state, Action<int, int, TState> body)
    {
        if (length <= 0)
        {
            return;
        }

        var threadCount = ParallelWorkerPool.ThreadCount;
        ParallelChunks(length, Math.Min(threadCount, length / MIN_ELEMENTS_PER_WORKER), state, body);
    }

    /// <summary>
    /// Runs <paramref name="body"/> over contiguous chunks using an explicit worker count.
    /// </summary>
    /// <typeparam name="TState">The state passed to each worker.</typeparam>
    /// <param name="length">The total number of elements.</param>
    /// <param name="workerCount">The requested worker count; clamped to <c>[1, ThreadCount]</c>.</param>
    /// <param name="state">The state passed to each worker.</param>
    /// <param name="body">The body invoked as <c>(start, length, state)</c>.</param>
    public static void ParallelChunks<TState>(int length, int workerCount, TState state, Action<int, int, TState> body)
    {
        if (length <= 0)
        {
            return;
        }

        var workers = Math.Clamp(workerCount, 1, ParallelWorkerPool.ThreadCount);
        if (workers <= 1)
        {
            body(0, length, state);
            return;
        }

        var chunkSize   = (length + workers - 1) / workers;
        var workerState = ChunkWorker<TState>.Rent(length, chunkSize, state, body);
        try
        {
            ParallelWorkerPool.For(workers, workerState.ExecuteAction);
        }
        finally
        {
            ChunkWorker<TState>.Return(workerState);
        }
    }
}
