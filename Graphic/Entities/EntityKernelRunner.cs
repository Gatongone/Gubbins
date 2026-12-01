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
    private EntityKernelPass? m_Idle;

    private EntityKernelRunner(Gpu gpu, Kernel kernel)
    {
        m_Gpu = gpu;
        m_Kernel = kernel;
    }

    /// <summary>
    /// Gets the number of threads in a group of the kernel.
    /// </summary>
    public int ThreadsPerGroup => m_Kernel.ThreadsPerGroup;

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
    /// Starts a pass over a query, whose dispatches finish when the pass is completed.
    /// </summary>
    /// <param name="chunks">The chunks the pass writes, taken from a <see cref="Chunks.Deferred"/> query.</param>
    /// <returns>The pass.</returns>
    /// <param name="chunks">The chunks the pass writes.</param>
    /// <param name="parameters">The block of the structure the kernel takes, which the pass owns until it completes.</param>
    public EntityKernelPass Begin(Chunks chunks, GpuBuffer? parameters = null)
    {
        // A pass is the unit a frame records, so the one of the last frame is taken again rather than built: it keeps the
        // blocks of the chunks it rented, which is what makes a pass over a query cost nothing on the heap.
        var pass = m_Idle;

        if (pass is null)
        {
            return EntityKernelPass.Start(this, chunks, parameters);
        }

        m_Idle = null;
        return pass.Restart(chunks, parameters);
    }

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
        m_Gpu.Memory.Release(block);
        m_Spare.Add(block);
    }

    /// <summary>
    /// Keeps a completed pass for the next frame, when there is not one waiting already.
    /// </summary>
    /// <param name="pass">The pass.</param>
    internal void Recycle(EntityKernelPass pass) => m_Idle ??= pass;

    /// <summary>
    /// Releases a block this runner adopted.
    /// </summary>
    /// <param name="block">The block.</param>
    internal void Release(GpuBlock block) => m_Gpu.Memory.Release(block);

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
    internal void Run(ReadOnlySpan<GpuBlock> blocks, ReadOnlySpan<int> counts, int length, GpuBlock? parameters)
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
    internal void Run<T>(ReadOnlySpan<GpuBlock> blocks, ReadOnlySpan<int> counts, int length, in T value) where T : unmanaged
    {
        var groups = (uint)((length + m_Kernel.ThreadsPerGroup - 1) / m_Kernel.ThreadsPerGroup);

        m_Kernel.Dispatch(blocks, counts, groups, in value);
    }

    /// <summary>
    /// Waits for the dispatches this runner recorded to finish, which is what makes the columns readable again.
    /// </summary>
    internal void Synchronize() => m_Gpu.Synchronize();
}