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
internal sealed class EntityKernelPass : IPublishedWork
{
    /// <summary>
    /// The number of segments a pass has to match before its columns are gathered into one buffer and dispatched once.
    /// </summary>
    /// <remarks>
    /// A dispatch costs a few microseconds on every backend - measured here, three on Metal, one on D3D12 - while moving
    /// a megabyte costs a fraction of a millisecond on the memory both processors share. Copying is therefore the cheaper
    /// way to run a query of many chunks: over a million entities in sixteen kilobyte chunks, nine hundred and seventy
    /// seven dispatches take ten milliseconds on Metal and the gathered pass takes one, and the same measurement on the
    /// desktop machine reads seven and two. Below the threshold the copies are the cost and the dispatches are not.
    /// </remarks>
    private const int GATHER_SEGMENTS = 32;

    private readonly EntityKernelRunner m_Runner;
    private ChunkLayout m_Chunks;
    private GpuBuffer? m_Parameters;
    private GpuBlock[] m_Blocks = Array.Empty<GpuBlock>();
    private EntityColumn[] m_Targets = Array.Empty<EntityColumn>();
    private int[] m_Counts = Array.Empty<int>();
    private int m_Chunk;
    private int m_Copied;
    private int m_Rented;
    private int m_Segments;
    private int m_Capacity;
    private bool m_Gathered;
    private int m_TargetColumn;
    private bool m_Completed;

    internal EntityKernelPass(EntityKernelRunner runner, ChunkLayout chunks, GpuBuffer? parameters)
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
    /// <param name="segments">The number of segments the pass walks.</param>
    /// <param name="parameters">The block of the structure the kernel takes.</param>
    /// <returns>The pass.</returns>
    internal static EntityKernelPass Start(EntityKernelRunner runner, ChunkLayout chunks, int segments, GpuBuffer? parameters)
        => new(runner, chunks, parameters) { m_Segments = segments };

    /// <summary>
    /// Starts this pass over another query, which is what the next frame of a projection does instead of taking a new one.
    /// </summary>
    /// <param name="chunks">The chunks the pass writes.</param>
    /// <param name="segments">The number of segments the pass walks.</param>
    /// <param name="parameters">The block of the structure the kernel takes.</param>
    /// <returns>The pass.</returns>
    internal EntityKernelPass Restart(ChunkLayout chunks, int segments, GpuBuffer? parameters)
    {
        m_Chunks = chunks;
        m_Parameters = parameters;
        m_Chunk = 0;
        m_Copied = 0;
        m_Rented = 0;
        m_Segments = segments;
        m_Capacity = 0;
        m_Gathered = false;
        m_TargetColumn = 0;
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
    internal void Run(ReadOnlySpan<EntityColumn> columns, GpuBuffer? parameters = null)
    {
        if (Gather(columns))
        {
            if (m_Chunk == m_Segments)
            {
                Array.Fill(m_Counts, m_Copied, 0, columns.Length);
                m_Runner.Dispatch(m_Runner.Gathered(columns.Length), m_Counts, m_Copied, parameters?.Block);
            }

            return;
        }

        var length = Bind(columns, out var blocks);

        if (length > 0)
        {
            m_Runner.Dispatch(blocks, m_Counts.AsSpan(0, blocks.Length), length, parameters?.Block);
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
    internal void Run<T>(ReadOnlySpan<EntityColumn> columns, in T value) where T : unmanaged
    {
        if (Gather(columns))
        {
            if (m_Chunk == m_Segments)
            {
                Array.Fill(m_Counts, m_Copied, 0, columns.Length);
                m_Runner.Dispatch(m_Runner.Gathered(columns.Length), m_Counts, m_Copied, in value);
            }

            return;
        }

        var length = Bind(columns, out var blocks);

        if (length > 0)
        {
            m_Runner.Dispatch(blocks, m_Counts.AsSpan(0, blocks.Length), length, in value);
        }
    }

    /// <summary>
    /// Copies the columns of one chunk into the buffers of the pass, which is worth it when a query has many segments:
    /// a dispatch costs several microseconds on every backend, so a query of hundreds of chunks spends milliseconds
    /// recording dispatches and a fraction of that moving the same bytes.
    /// </summary>
    /// <param name="columns">The columns, the writable one last.</param>
    /// <returns><see langword="true"/> when the chunk was gathered.</returns>
    private bool Gather(ReadOnlySpan<EntityColumn> columns)
    {
        if (m_Segments < GATHER_SEGMENTS || columns.Length == 0)
        {
            return false;
        }

        var length = int.MaxValue;

        foreach (var column in columns)
        {
            length = Math.Min(length, column.Length);
        }

        if (length <= 0)
        {
            return false;
        }

        // Every chunk holds as many elements as the first one but the last, so the first is the capacity: it is an upper
        // bound the pass never has to walk the query to find.
        if (!m_Gathered)
        {
            m_Capacity = (int)Math.Min(int.MaxValue, (long)length * m_Segments);
            m_Gathered = true;
        }

        if (m_Targets.Length < m_Segments)
        {
            m_Targets = new EntityColumn[m_Segments];
        }

        if (m_Counts.Length < columns.Length)
        {
            m_Counts = new int[columns.Length];
        }

        for (var index = 0; index < columns.Length; index++)
        {
            m_Runner.CopyInto(index, columns[index], length, m_Capacity, m_Copied);
        }

        // The column the kernel writes is the one it declares last, and it is the one that comes back.
        m_Targets[m_Chunk] = columns[columns.Length - 1];
        m_TargetColumn = columns.Length - 1;
        m_Chunk++;
        m_Copied += length;

        return true;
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
    /// Marks the pass as recorded, which is what lets the next synchronization report its write.
    /// </summary>
    /// <remarks>
    /// A dispatch is recorded rather than executed, so this cannot report the write itself: the pass registers with the
    /// layer and the wait that makes its bytes readable enters it. A caller with several passes completes each of them
    /// and waits once, which is why the wait belongs there and not here.
    /// </remarks>
    internal void Complete()
    {
        if (m_Completed)
        {
            return;
        }

        m_Completed = true;
        m_Runner.Publish(this);
    }

    /// <summary>
    /// Reports the write of this pass, which the layer enters once the dispatches recorded before it have run.
    /// </summary>
    /// <remarks>
    /// The bytes of every dispatch the pass recorded have landed here, so a reader that captured a version before the
    /// wait cannot observe the write half done.
    /// </remarks>
    void IPublishedWork.Published()
    {
        if (m_Gathered)
        {
            var offset = 0;

            for (var index = 0; index < m_Chunk; index++)
            {
                var target = m_Targets[index];

                m_Runner.CopyOut(m_TargetColumn, target, offset);
                offset += target.Length;
            }
        }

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