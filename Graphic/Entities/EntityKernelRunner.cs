using Gubbins.Entities;

namespace Gubbins.Graphic.Entities;

/// <summary>
/// Runs one kernel over the component columns of a query, one chunk at a time, over the bytes the entity storage
/// already wrote.
/// </summary>
/// <remarks>
/// <para>
/// A chunk allocates its columns from the allocator the layer owns, so binding a column is adopting a block rather than
/// copying it. This type is the whole of that binding: it adopts the columns of one chunk, dispatches the kernel
/// over them, and lets them go again, and it does so for every chunk a query matches.
/// </para>
/// <para>
/// The dispatches are recorded, not waited for. <see cref="Begin"/> hands back a pass that finishes them, which is what
/// lets a frame record several kernels and synchronize once.
/// </para>
/// <para>
/// It is created for one kernel by the projection the generator emits beside a <c>[Pass]</c> method, and it is not
/// meant to be used directly: the overloads that do are named after the kernel and take the repository the entities
/// come from.
/// </para>
/// </remarks>
public sealed class EntityKernelRunner
{
    private readonly Gpu m_Gpu;
    private readonly Kernel m_Kernel;
    private readonly List<GpuBlock> m_Spare = new();
    private GpuBlock[] m_Gathered = Array.Empty<GpuBlock>();
    private EntityKernelPass? m_Idle;
    private EntityKernelPass? m_Current;

    private EntityKernelRunner(Gpu gpu, Kernel kernel)
    {
        m_Gpu = gpu;
        m_Kernel = kernel;
    }

    /// <summary>
    /// Whether the kernel of this runner was loaded on <paramref name="gpu"/>.
    /// </summary>
    /// <param name="gpu">The layer to test.</param>
    /// <returns><see langword="true"/> when the dispatches of this runner belong to that layer.</returns>
    internal bool BelongsTo(Gpu gpu) => ReferenceEquals(m_Gpu, gpu);

    /// <summary>
    /// Loads the kernel this runner dispatches.
    /// </summary>
    /// <param name="gpu">The layer the kernel runs on.</param>
    /// <param name="kernelName">The name the kernel's artifact was built under.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
    /// <returns>The runner.</returns>
    /// <exception cref="GpuExecutionException">
    /// Thrown when the artifact for this device is missing, which is what a kernel the device cannot run looks like.
    /// </exception>
    public static EntityKernelRunner Create(Gpu gpu, string kernelName, KernelShape shape = default)
    {
        if (gpu is null)
        {
            throw new ArgumentNullException(nameof(gpu));
        }

        if (string.IsNullOrEmpty(kernelName))
        {
            throw new ArgumentException("A kernel name is required.", nameof(kernelName));
        }

        // The projection is called once per frame, so the runner of a kernel is built the first time and kept: the kernel
        // it dispatches is cached by the layer anyway, and a new runner per call would be an allocation per frame for no
        // reason.
        if (gpu.TryGetShared(kernelName, out var existing) && existing is EntityKernelRunner cached)
        {
            return cached;
        }

        var runner = new EntityKernelRunner(gpu, gpu.LoadKernel(kernelName, GpuIntrinsics.DefaultThreadsPerGroup, shape));
        gpu.SetShared(kernelName, runner);

        return runner;
    }

    /// <summary>
    /// Starts a pass over a query, which <see cref="Complete"/> finishes.
    /// </summary>
    /// <param name="chunks">The chunks the pass writes, taken from a <see cref="ChunkLayout.Deferred"/> query.</param>
    /// <param name="segments">The number of segments the pass walks.</param>
    /// <param name="parameters">The block of the structure the kernel takes, which the pass owns until it completes.</param>
    public void Begin(ChunkLayout chunks, int segments, GpuBuffer? parameters = null)
    {
        // A pass is the unit a caller records, so the one of the last completion is taken again rather than built: it
        // keeps the blocks of the chunks it rented, which is what makes a pass over a query cost nothing on the heap.
        var pass = m_Idle;

        if (pass is null)
        {
            pass = EntityKernelPass.Start(this, chunks, segments, parameters);
        }
        else
        {
            m_Idle = null;
            pass = pass.Restart(chunks, segments, parameters);
        }

        m_Current = pass;
    }

    /// <summary>
    /// Dispatches the kernel over the columns of one chunk of the pass that was begun last, in the order the kernel
    /// declares them.
    /// </summary>
    /// <param name="columns">The columns, the writable one last.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <remarks>
    /// The dispatch runs over as many elements as every column holds, so a chunk of several columns stops at the shortest
    /// of them. It is recorded rather than waited for, so a pass over every chunk of a query costs one wait.
    /// </remarks>
    public void Run(ReadOnlySpan<EntityColumn> columns, GpuBuffer? parameters = null) => Current.Run(columns, parameters);

    /// <summary>
    /// Dispatches the kernel over the columns of one chunk, with the structure it takes as one value.
    /// </summary>
    /// <typeparam name="T">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="columns">The columns, the writable one last.</param>
    /// <param name="value">The structure every dispatch of the pass is given.</param>
    /// <remarks>
    /// The value is copied into the slot of the dispatch it belongs to, so a pass over a query neither allocates a buffer
    /// for it nor holds a block of its own.
    /// </remarks>
    public void Run<T>(ReadOnlySpan<EntityColumn> columns, in T value) where T : unmanaged => Current.Run(columns, in value);

    /// <summary>
    /// Completes the pass that was begun last, which the next synchronization reports.
    /// </summary>
    /// <exception cref="InvalidOperationException">No pass was begun for this runner.</exception>
    public void Complete() => Current.Complete();

    /// <summary>
    /// Gets the pass the dispatches of this runner belong to, which is the one that was begun last.
    /// </summary>
    /// <exception cref="InvalidOperationException">No pass was begun for this runner.</exception>
    private EntityKernelPass Current => m_Current ?? throw new InvalidOperationException(
        "A pass is begun on the runner before its chunks are dispatched, and completed after them.");

    /// <summary>
    /// Copies one chunk of a column into the buffer the pass gathers the column into.
    /// </summary>
    /// <param name="column">The column of the kernel.</param>
    /// <param name="source">The chunk of that column.</param>
    /// <param name="length">The number of elements the chunk holds.</param>
    /// <param name="elements">The number of elements the gathered buffer holds.</param>
    /// <param name="offset">The element offset this chunk starts at in the gathered buffer.</param>
    internal unsafe void CopyInto(int column, EntityColumn source, int length, int elements, int offset)
    {
        var elementSize = source.Bytes / (nuint)source.Length;
        var needed = (nuint)((long)elements * (long)elementSize);

        if (m_Gathered.Length <= column)
        {
            var grown = new GpuBlock[Math.Max(column + 1, m_Gathered.Length * 2)];
            Array.Copy(m_Gathered, grown, m_Gathered.Length);
            m_Gathered = grown;
        }

        var block = m_Gathered[column];

        if (block is null || block.Length < needed)
        {
            if (block is not null)
            {
                m_Gpu.Memory.Release(block);
            }

            block = m_Gpu.Memory.Allocate(needed, GpuAccess.Shared);
            m_Gathered[column] = block;
        }

        m_Gpu.Memory.Upload(block, (nuint)((long)offset * (long)elementSize), new ReadOnlySpan<byte>((void*)source.Address, (int)((long)length * (long)elementSize)));
    }

    /// <summary>
    /// Copies one chunk of a column back out of the buffer the pass gathered it into.
    /// </summary>
    /// <param name="column">The column of the kernel.</param>
    /// <param name="target">The chunk of that column.</param>
    /// <param name="offset">The element offset this chunk starts at in the gathered buffer.</param>
    internal unsafe void CopyOut(int column, EntityColumn target, int offset)
    {
        var elementSize = target.Bytes / (nuint)target.Length;
        var bytes = (int)((long)target.Length * (long)elementSize);
        var block = m_Gathered[column];

        new ReadOnlySpan<byte>((void*)((byte*)block.CpuView().GetPinnableReference() + 0), 0);
        block.CpuView().Slice((int)((long)offset * (long)elementSize), bytes).CopyTo(new Span<byte>((void*)target.Address, bytes));
    }

    /// <summary>
    /// Gets the gathered buffers of a pass, in the order the kernel declares its columns.
    /// </summary>
    /// <param name="count">The number of columns.</param>
    /// <returns>The blocks the gathered columns live in.</returns>
    internal ReadOnlySpan<GpuBlock> Gathered(int count) => m_Gathered.AsSpan(0, count);
    /// <summary>
    /// Hands a completed pass to the layer, which enters it where it publishes the device's writes.
    /// </summary>
    /// <param name="pass">The pass that recorded the dispatches.</param>
    internal void Publish(EntityKernelPass pass) => m_Gpu.Publish(pass);

    /// <summary>
    /// Takes a block for a column of a chunk, pointing one the last pass gave back at it when there is one.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <returns>The block, which the pass gives back when it completes.</returns>
    internal unsafe GpuBlock Rent(EntityColumn column)
    {
        var index = m_Spare.Count - 1;
        var block = index < 0 ? null : m_Spare[index];

        if (index >= 0)
        {
            m_Spare.RemoveAt(index);
        }

        return m_Gpu.Memory.Adopt(block, (void*)column.Address, column.Bytes, GpuAccess.Shared);
    }

    /// <summary>
    /// Takes back a block a pass rented, which the next pass points at the memory of one of its columns.
    /// </summary>
    /// <param name="block">The block.</param>
    internal void Return(GpuBlock block)
    {
        // A block given back twice would be handed to two columns of one chunk and released twice, so the list is the
        // record of what is still in it rather than a place to append blindly.
        if (m_Spare.Contains(block))
        {
            return;
        }

        m_Gpu.Memory.Release(block);
        m_Spare.Add(block);
    }

    /// <summary>
    /// Keeps a completed pass for the next frame, when there is not one waiting already.
    /// </summary>
    /// <param name="pass">The pass.</param>
    internal void Recycle(EntityKernelPass pass)
    {
        if (ReferenceEquals(m_Current, pass))
        {
            m_Current = null;
        }

        m_Idle ??= pass;
    }

    /// <summary>
    /// Records a dispatch over the blocks a pass adopted.
    /// </summary>
    /// <param name="blocks">The blocks, in binding order.</param>
    /// <param name="counts">The element count of every block.</param>
    /// <param name="length">The number of elements the kernel works over.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <remarks>
    /// The block the counts are written into belongs to the kernel, which rotates it so that the dispatches of a pass that
    /// are in flight together each read their own.
    /// </remarks>
    internal void Dispatch(ReadOnlySpan<GpuBlock> blocks, ReadOnlySpan<int> counts, int length, GpuBlock? parameters)
    {
        var groups = (uint)((length + m_Kernel.ThreadsPerGroup - 1) / m_Kernel.ThreadsPerGroup);

        m_Kernel.Dispatch(blocks, counts, groups, parameters);
    }

    /// <summary>
    /// Records a dispatch over the blocks a pass adopted, with the structure the kernel takes as one value.
    /// </summary>
    /// <typeparam name="T">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="blocks">The blocks, in binding order.</param>
    /// <param name="counts">The element count of every block.</param>
    /// <param name="length">The number of elements the kernel works over.</param>
    /// <param name="value">The structure, which is copied into the slot of this dispatch.</param>
    /// <remarks>
    /// The value goes into the slot the kernel keeps for the dispatch, so a pass over a query does not upload a block for
    /// it and the frame that runs the pass allocates nothing.
    /// </remarks>
    internal void Dispatch<T>(ReadOnlySpan<GpuBlock> blocks, ReadOnlySpan<int> counts, int length, in T value) where T : unmanaged
    {
        var groups = (uint)((length + m_Kernel.ThreadsPerGroup - 1) / m_Kernel.ThreadsPerGroup);

        m_Kernel.Dispatch(blocks, counts, groups, in value);
    }

}