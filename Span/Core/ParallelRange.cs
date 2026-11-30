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
    /// The range length below which handing the range to the pool costs more than the range itself.
    /// </summary>
    /// <remarks>
    /// A worker has to be woken and the calling thread has to wait for it, which on a twelve core machine costs
    /// around a fifth of a millisecond; an elementwise operation has to run over a few hundred thousand elements
    /// before that is earned back. Generated projections read this so the decision is made in one place.
    /// </remarks>
    public const int ChunkingThreshold = 262_144;

    /// <summary>
    /// The number of elements one worker should own before waking it is worth the wake-up.
    /// </summary>
    public const int ElementsPerWorker = 32_768;

    /// <summary>
    /// The number of workers worth waking to run <paramref name="length"/> elements.
    /// </summary>
    /// <param name="length">The number of elements to run over.</param>
    /// <returns>At least one worker, and never more than the pool has.</returns>
    /// <remarks>
    /// A caller that splits something other than elements, such as the segments of an entity query, hands the number
    /// of elements it is about to run over so that the worker count follows the work and not the count of segments.
    /// </remarks>
    public static int WorkersFor(int length) => Math.Clamp(length / ElementsPerWorker, 1, ParallelWorkerPool.ThreadCount);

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