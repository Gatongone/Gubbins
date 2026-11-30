using Gubbins.Entities;

namespace Gubbins.Graphic.Entities;

/// <summary>
/// One recorded pass of a kernel over the entities a query matches.
/// </summary>
/// <remarks>
/// <para>
/// A pass exists so that a frame can record several kernels and wait once: the dispatches are already queued when
/// <see cref="Complete"/> is called, and completing waits for them, makes the columns readable again, and puts the write
/// on the repository's timeline.
/// </para>
/// <para>
/// The order matters. The chunks were taken from a deferred query, so nothing was stamped when the layouts were taken;
/// stamping them before the device finished would tell a reader the write had landed while the bytes were still in
/// flight.
/// </para>
/// <para>
/// It is an error to leave a pass uncompleted: the columns stay unreadable and the write never joins the timeline.
/// </para>
/// </remarks>
public sealed class EntityKernelPass
{
    private readonly EntityKernelRunner m_Runner;
    private readonly Chunks m_Chunks;
    private readonly GpuBlock m_Lengths;
    private readonly GpuBuffer? m_Parameters;
    private bool m_Completed;

    internal EntityKernelPass(EntityKernelRunner runner, Chunks chunks, GpuBlock lengths, GpuBuffer? parameters)
    {
        m_Runner = runner;
        m_Chunks = chunks;
        m_Lengths = lengths;
        m_Parameters = parameters;
    }

    /// <summary>
    /// Gets the block the element counts are written into, which every dispatch of the pass reuses.
    /// </summary>
    internal GpuBlock Lengths => m_Lengths;

    /// <summary>
    /// Starts a pass over a query.
    /// </summary>
    /// <param name="runner">The runner that records the dispatches.</param>
    /// <param name="chunks">The chunks the pass writes.</param>
    /// <returns>The pass.</returns>
    internal static EntityKernelPass Start(EntityKernelRunner runner, Chunks chunks, GpuBuffer? parameters)
        => new(runner, chunks, runner.AllocateLengths(), parameters);

    /// <summary>
    /// Dispatches the kernel over one chunk's two columns, reusing the block the pass holds the counts in.
    /// </summary>
    /// <typeparam name="TSource">The element type of the column the kernel reads.</typeparam>
    /// <typeparam name="TTarget">The element type of the column the kernel writes.</typeparam>
    /// <param name="source">The column the kernel reads.</param>
    /// <param name="target">The column the kernel writes.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    public void Run<TSource, TTarget>(Span<TSource> source, Span<TTarget> target, GpuBuffer? parameters = null)
        where TSource : unmanaged
        where TTarget : unmanaged
        => m_Runner.Run(source, target, parameters, m_Lengths);

    /// <summary>
    /// Dispatches the kernel over three columns, which is the shape a system needs when it reads two and writes one.
    /// </summary>
    /// <typeparam name="TFirst">The element type of the first column.</typeparam>
    /// <typeparam name="TSecond">The element type of the second column.</typeparam>
    /// <typeparam name="TTarget">The element type of the column the kernel writes.</typeparam>
    /// <param name="first">The first column.</param>
    /// <param name="second">The second column.</param>
    /// <param name="target">The column the kernel writes.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    public void Run<TFirst, TSecond, TTarget>(Span<TFirst> first, Span<TSecond> second, Span<TTarget> target, GpuBuffer? parameters = null)
        where TFirst : unmanaged
        where TSecond : unmanaged
        where TTarget : unmanaged
    {
        var length = Math.Min(Math.Min(first.Length, second.Length), target.Length);

        if (length == 0)
        {
            return;
        }

        var blocks = new GpuBlock[3];

        blocks[0] = m_Runner.Adopt(first);
        blocks[1] = m_Runner.Adopt(second);
        blocks[2] = m_Runner.Adopt(target);

        try
        {
            m_Runner.Run(blocks, new[] { length, length, length }, length, parameters, m_Lengths);
        }
        finally
        {
            for (var index = 0; index < blocks.Length; index++)
            {
                m_Runner.Release(blocks[index]);
            }
        }
    }

    /// <summary>
    /// Waits for the recorded dispatches, then reports the write to the repository.
    /// </summary>
    public void Complete()
    {
        if (m_Completed)
        {
            return;
        }

        m_Completed = true;

        try
        {
            m_Runner.Synchronize();
        }
        finally
        {
            m_Chunks.MarkWritten();
            m_Runner.ReleaseLengths(m_Lengths);
            m_Parameters?.Dispose();
        }
    }
}
