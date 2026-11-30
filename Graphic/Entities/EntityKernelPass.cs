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
    private Chunks m_Chunks;
    private GpuBuffer? m_Parameters;
    private GpuBlock[] m_Blocks = Array.Empty<GpuBlock>();
    private int[] m_Counts = Array.Empty<int>();
    private int m_Chunk;
    private int m_Rented;
    private bool m_Completed;

    internal EntityKernelPass(EntityKernelRunner runner, Chunks chunks, GpuBuffer? parameters)
    {
        m_Runner = runner;
        m_Chunks = chunks;
        m_Parameters = parameters;
    }

    /// <summary>
    /// Starts a pass over a query.
    /// </summary>
    /// <param name="runner">The runner that records the dispatches.</param>
    /// <param name="chunks">The chunks the pass writes.</param>
    /// <param name="parameters">The block of the structure the kernel takes.</param>
    /// <returns>The pass.</returns>
    internal static EntityKernelPass Start(EntityKernelRunner runner, Chunks chunks, GpuBuffer? parameters)
        => new(runner, chunks, parameters);

    /// <summary>
    /// Starts this pass over another query, which is what the next frame of a projection does instead of taking a new one.
    /// </summary>
    /// <param name="chunks">The chunks the pass writes.</param>
    /// <param name="parameters">The block of the structure the kernel takes.</param>
    /// <returns>The pass.</returns>
    internal EntityKernelPass Restart(Chunks chunks, GpuBuffer? parameters)
    {
        m_Chunks = chunks;
        m_Parameters = parameters;
        m_Chunk = 0;
        m_Rented = 0;
        m_Completed = false;

        return this;
    }

    /// <summary>
    /// Dispatches the kernel over the columns of one chunk, in the order the kernel declares them.
    /// </summary>
    /// <param name="columns">The columns, the writable one last.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <remarks>
    /// The dispatch runs over as many elements as every column holds, so a pass over a chunk of several columns stops at
    /// the shortest of them. It is recorded rather than waited for, so a pass over every chunk of a query costs one wait.
    /// </remarks>
    public void Run(ReadOnlySpan<EntityColumn> columns, GpuBuffer? parameters = null)
    {
        var length = Bind(columns, out var blocks);

        if (length > 0)
        {
            m_Runner.Run(blocks, m_Counts.AsSpan(0, blocks.Length), length, parameters?.Block);
        }
    }

    /// <summary>
    /// Dispatches the kernel over the columns of one chunk and the structure it takes as one value.
    /// </summary>
    /// <typeparam name="T">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="columns">The columns, the writable one last.</param>
    /// <param name="value">The structure every dispatch of the pass is given.</param>
    /// <remarks>
    /// The value is copied into the slot of the dispatch it belongs to, so a pass over a query neither allocates a buffer
    /// for it nor holds a block of its own.
    /// </remarks>
    public void Run<T>(ReadOnlySpan<EntityColumn> columns, in T value) where T : unmanaged
    {
        var length = Bind(columns, out var blocks);

        if (length > 0)
        {
            m_Runner.Run(blocks, m_Counts.AsSpan(0, blocks.Length), length, in value);
        }
    }

    /// <summary>
    /// Binds the columns of one chunk to blocks of the pass, and answers the blocks and the number of elements they share.
    /// </summary>
    /// <param name="columns">The columns, the writable one last.</param>
    /// <param name="blocks">When the method returns, the blocks of the chunk.</param>
    /// <returns>The number of elements every column of the chunk shares, or zero when there is nothing to dispatch.</returns>
    private int Bind(ReadOnlySpan<EntityColumn> columns, out ReadOnlySpan<GpuBlock> blocks)
    {
        blocks = default;

        var length = int.MaxValue;

        foreach (var column in columns)
        {
            length = Math.Min(length, column.Length);
        }

        if (columns.Length == 0 || length <= 0)
        {
            return 0;
        }

        // Every chunk of the pass is bound where it lies, and its blocks stay the pass's until it is completed: the counts
        // of a recorded dispatch are read when the device runs it, so a block cannot be pointed at the next chunk before
        // then.
        var offset = m_Chunk * columns.Length;
        var needed = offset + columns.Length;

        if (m_Blocks.Length < needed)
        {
            var grown = new GpuBlock[Math.Max(needed, m_Blocks.Length * 2)];
            Array.Copy(m_Blocks, grown, m_Blocks.Length);
            m_Blocks = grown;
        }

        if (m_Counts.Length < columns.Length)
        {
            m_Counts = new int[columns.Length];
        }

        for (var index = 0; index < columns.Length; index++)
        {
            m_Blocks[offset + index] = m_Runner.Rent(columns[index]);
            m_Counts[index] = length;
        }

        m_Chunk++;
        m_Rented = needed;

        blocks = m_Blocks.AsSpan(offset, columns.Length);
        return length;
    }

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
    {
        Span<EntityColumn> columns = stackalloc EntityColumn[2];

        columns[0] = EntityColumn.From(source);
        columns[1] = EntityColumn.From(target);

        Run(columns, parameters);
    }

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
        Span<EntityColumn> columns = stackalloc EntityColumn[3];

        columns[0] = EntityColumn.From(first);
        columns[1] = EntityColumn.From(second);
        columns[2] = EntityColumn.From(target);

        Run(columns, parameters);
    }

    /// <summary>
    /// Waits for the recorded dispatches, then reports the write to the repository.
    /// </summary>
    /// <remarks>
    /// The dispatches of the pass were recorded as they were made, so this is the one wait they cost, and the write is
    /// only reported to the repository once it has landed.
    /// </remarks>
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

            // The dispatches have finished, so the blocks are pointed at the next chunk's memory by the next pass rather
            // than allocated again, and the pass itself goes back to the runner it came from.
            for (var index = 0; index < m_Rented; index++)
            {
                m_Runner.Return(m_Blocks[index]);
                m_Blocks[index] = null!;
            }

            m_Rented = 0;
            m_Chunk = 0;
            m_Parameters?.Dispose();
            m_Parameters = null;

            m_Runner.Recycle(this);
        }
    }
}
