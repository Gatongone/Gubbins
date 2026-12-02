namespace Gubbins.Span;

/// <summary>
/// Runs a range body once across the pooled worker threads, splitting the index range into contiguous chunks.
/// </summary>
/// <remarks>
/// This is the bulk-dispatch counterpart to <see cref="ISpanNumberOperation{T}"/>: instead of invoking a span
/// operation once per segment, callers hand the whole element range to one dispatch, and each worker processes
/// a contiguous slice. Workers are woken once per call, so the per-segment synchronization cost disappears.
/// </remarks>
public static class ParallelRange
{
    /// <summary>
    /// The range length below which handing the range to the pool costs more than the range itself, which is the
    /// length that fills two workers.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Waking the pool costs a few microseconds, and the calling thread only waits, so a split has to earn that back
    /// on the workers alone. Measured on a twelve core machine with ten pool threads: eight to thirty-two thousand
    /// elements run at the same speed either way, sixty-five thousand is the first length the split wins on (1.1 to
    /// 1.3 times), and a few hundred thousand is where it wins most (2 to 3 times). Past that the loop becomes memory
    /// bound and the gain flattens out, without turning into a loss.
    /// </para>
    /// <para>
    /// A length is a proxy for the work, not the work itself: an element that costs more earns its split at a shorter
    /// range and an element that is one add earns it at a longer one. Generated projections read this so that the
    /// decision is made in one place rather than in every emitter.
    /// </para>
    /// </remarks>
    public const int CHUNKING_THRESHOLD = 2 * ELEMENTS_PER_WORKER;

    /// <summary>
    /// The number of elements one worker should own before waking it is worth the wake-up.
    /// </summary>
    /// <remarks>
    /// A worker handed less than a few times the wake-up in work spends more time being woken than working. At the
    /// cost of an elementwise operation on this hardware, thirty-two thousand elements is around ten microseconds of
    /// work per worker, which keeps the wake-up at about a third of what the worker then does.
    /// </remarks>
    public const int ELEMENTS_PER_WORKER = 32_768;

    /// <summary>
    /// The number of workers worth waking to run <paramref name="length"/> elements.
    /// </summary>
    /// <param name="length">The number of elements to run over.</param>
    /// <returns>At least one worker, and never more than the pool has.</returns>
    /// <remarks>
    /// A caller that splits something other than elements, such as the segments of an entity query, hands the number
    /// of elements it is about to run over so that the worker count follows the work and not the count of segments.
    /// </remarks>
    public static int WorkersFor(int length) => Math.Clamp(length / ELEMENTS_PER_WORKER, 1, ParallelWorkerPool.ThreadCount);

    /// <summary>
    /// The number of bytes of working set one worker should own before waking it is worth the wake-up.
    /// </summary>
    /// <remarks>
    /// An elementwise operation reads and writes one element per element it visits, so past a few threads it stops
    /// being a question of arithmetic and becomes one of memory: the loop saturates the bandwidth of the machine and
    /// further workers only contend for it.
    /// </remarks>
    public const int BYTES_PER_WORKER = 128 * 1024;

    /// <summary>
    /// The number of workers worth waking to run over <paramref name="bytes"/> of working set.
    /// </summary>
    /// <param name="bytes">The bytes one pass over the columns reads and writes.</param>
    /// <returns>At least one worker, and never more than the pool has or the machine runs well.</returns>
    /// <remarks>
    /// <para>
    /// The count follows the bytes, because a pass has to have something to hand each worker: an eighth of a megabyte
    /// of working set per worker is what the wake-up is worth. It is then capped at
    /// <see cref="WORKERS_PER_THREE_PROCESSORS"/> of every three processors: the calling thread is one of the threads
    /// running, something else always runs beside it, and a batch that asks for every hardware thread waits for the
    /// slowest one of them to be scheduled.
    /// </para>
    /// <para>
    /// Measured over two thousand back to back passes of a million entity <c>distance += velocity * delta</c> on this
    /// six core machine, as the mean and the ninetieth percentile of one pass: two workers 0.149 / 0.174 ms, four
    /// 0.110 / 0.127, six 0.095 / 0.096, eight 0.083 / 0.082, and eleven 0.264 / 0.364. Eleven is the pool's whole
    /// width and it is worse than half of it: the passes that find every core free are fast and the others wait, so the
    /// cap is what keeps a pass from asking for a lottery. Both runs were taken with tiered compilation off, since the
    /// build this is compared against is compiled ahead of time and a tiered first run reads as a property of the code
    /// when it is only a property of the measurement.
    /// </para>
    /// <para>
    /// A generated projection asks for this, because a projection knows the element types of its columns and therefore
    /// how much memory it touches; a caller that only knows a length asks for <see cref="WorkersFor"/>.
    /// </para>
    /// </remarks>
    public static int WorkersForBytes(long bytes)
    {
        var cap = Math.Max(1, Environment.ProcessorCount * WORKERS_PER_THREE_PROCESSORS / 3);
        cap = Math.Min(cap, ParallelWorkerPool.ThreadCount);

        return (int)Math.Clamp(bytes / BYTES_PER_WORKER, 1, cap);
    }

    /// <summary>
    /// The number of workers one pass puts to work per three processors of the machine.
    /// </summary>
    /// <remarks>
    /// Two thirds leaves the machine a core's worth of slack at every size, which is what the measurements above show
    /// paying for itself: the caller spins while the batch runs, so a batch that takes every hardware thread has no room
    /// to be scheduled in and the last slice decides when the pass ends.
    /// </remarks>
    private const int WORKERS_PER_THREE_PROCESSORS = 2;

    /// <summary>
    /// Runs <paramref name="body"/> over contiguous ranges of <c>[0, length)</c> across the worker pool.
    /// The number of workers is derived from the length, at most one worker per 32,768 elements.
    /// </summary>
    /// <typeparam name="TState">The state passed to each worker.</typeparam>
    /// <param name="length">The total number of elements to process.</param>
    /// <param name="state">The state passed to each worker.</param>
    /// <param name="body">The body invoked as <c>(start, length, state)</c> for each worker range.</param>
    public static void For<TState>(int length, TState state, Action<int, int, TState> body) => ParallelSimdExecutor.ParallelChunks(length, state, body);

    /// <summary>
    /// Runs <paramref name="body"/> over contiguous ranges of <c>[0, length)</c> with an explicit worker count.
    /// </summary>
    /// <typeparam name="TState">The state passed to each worker.</typeparam>
    /// <param name="length">The total number of elements to process.</param>
    /// <param name="workerCount">The requested worker count; clamped to <c>[1, ThreadCount]</c>.</param>
    /// <param name="state">The state passed to each worker.</param>
    /// <param name="body">The body invoked as <c>(start, length, state)</c> for each worker range.</param>
    public static void For<TState>(int length, int workerCount, TState state, Action<int, int, TState> body)
        => ParallelSimdExecutor.ParallelChunks(length, workerCount, state, body);
}