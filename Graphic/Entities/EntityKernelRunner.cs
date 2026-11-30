using Gubbins.Entities;
using Gubbins.Unsafe;

namespace Gubbins.Graphic.Entities;

/// <summary>
/// Runs one kernel over the component columns of a query, one chunk at a time, over the bytes the entity storage
/// already wrote.
/// </summary>
/// <remarks>
/// <para>
/// A chunk allocates its columns from the allocator the layer owns, so binding a column is adopting a block rather than
/// copying it. This type is the whole of that binding: it adopts the two columns of one chunk, dispatches the kernel
/// over them, and lets them go again, and it does so for every chunk a query matches.
/// </para>
/// <para>
/// The dispatches are recorded, not waited for. <see cref="Begin"/> hands back a pass that finishes them, which is what
/// lets a frame record several kernels and synchronize once.
/// </para>
/// <para>
/// It is created for one kernel by the projection the generator emits beside a <c>[Kernel]</c> method, and it is not
/// meant to be used directly: the overloads that do are named after the kernel and take the repository the entities
/// come from.
/// </para>
/// </remarks>
public sealed class EntityKernelRunner
{
    /// <summary>
    /// The size of the block that carries the element counts of the buffers.
    /// </summary>
    internal const int LengthsSize = 16;

    private readonly Gpu m_Gpu;
    private readonly Kernel m_Kernel;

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

        return new EntityKernelRunner(gpu, gpu.LoadKernel(kernelName, GpuIntrinsics.DefaultThreadsPerGroup, shape));
    }

    /// <summary>
    /// Starts a pass over a query, whose dispatches finish when the pass is completed.
    /// </summary>
    /// <param name="chunks">The chunks the pass writes, taken from a <see cref="Chunks.Deferred"/> query.</param>
    /// <returns>The pass.</returns>
    /// <param name="chunks">The chunks the pass writes.</param>
    /// <param name="parameters">The block of the structure the kernel takes, which the pass owns until it completes.</param>
    public EntityKernelPass Begin(Chunks chunks, GpuBuffer? parameters = null) => EntityKernelPass.Start(this, chunks, parameters);

    /// <summary>
    /// Allocates the block a pass writes the element counts into.
    /// </summary>
    /// <returns>The block.</returns>
    internal GpuBlock AllocateLengths() => m_Gpu.Memory.Allocate(LengthsSize, GpuAccess.Shared);

    /// <summary>
    /// Releases the block a pass wrote the element counts into.
    /// </summary>
    /// <param name="lengths">The block.</param>
    internal void ReleaseLengths(GpuBlock lengths) => m_Gpu.Memory.Release(lengths);

    /// <summary>
    /// Dispatches the kernel over one chunk's two columns.
    /// </summary>
    /// <typeparam name="TSource">The element type of the column the kernel reads.</typeparam>
    /// <typeparam name="TTarget">The element type of the column the kernel writes.</typeparam>
    /// <param name="source">The column the kernel reads.</param>
    /// <param name="target">The column the kernel writes.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <param name="lengths">The block the element counts are written into, which a pass reuses for every chunk.</param>
    /// <remarks>
    /// The columns are adopted for the duration of the call and released before it returns, so the caller's chunk
    /// layout stays the owner of the bytes either way.
    /// </remarks>
    internal void Run<TSource, TTarget>(Span<TSource> source, Span<TTarget> target, GpuBuffer? parameters, GpuBlock lengths)
        where TSource : unmanaged
        where TTarget : unmanaged
    {
        var length = Math.Min(source.Length, target.Length);

        if (length == 0)
        {
            return;
        }

        var sourceBlock = Adopt(source);
        var targetBlock = Adopt(target);

        try
        {
            var groups = (uint) ((length + m_Kernel.ThreadsPerGroup - 1) / m_Kernel.ThreadsPerGroup);

            m_Kernel.Dispatch(sourceBlock, length, targetBlock, length, groups, parameters?.Block, lengths);
        }
        finally
        {
            m_Gpu.Memory.Release(sourceBlock);
            m_Gpu.Memory.Release(targetBlock);
        }
    }

    /// <summary>
    /// Releases a block this runner adopted.
    /// </summary>
    /// <param name="block">The block.</param>
    internal void Release(GpuBlock block) => m_Gpu.Memory.Release(block);

    /// <summary>
    /// Records a dispatch over the blocks a pass adopted, writing one count per block.
    /// </summary>
    /// <param name="blocks">The blocks, in binding order.</param>
    /// <param name="counts">The element count of every block.</param>
    /// <param name="length">The number of elements the kernel works over.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <param name="lengths">The block the counts are written into.</param>
    internal void Run(GpuBlock[] blocks, int[] counts, int length, GpuBuffer? parameters, GpuBlock lengths)
    {
        var groups = (uint) ((length + m_Kernel.ThreadsPerGroup - 1) / m_Kernel.ThreadsPerGroup);

        m_Kernel.Dispatch(blocks, counts, groups, parameters?.Block, lengths);
    }

    /// <summary>
    /// Waits for the dispatches this runner recorded to finish, which is what makes the columns readable again.
    /// </summary>
    internal void Synchronize() => m_Gpu.Synchronize();

    /// <summary>
    /// Adopts one column as a block the device binds.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <param name="column">The column.</param>
    /// <returns>The block, which the caller releases.</returns>
    internal unsafe GpuBlock Adopt<T>(Span<T> column) where T : unmanaged
    {
        var pointer = (void*) Native.GetFirstElementAddress(column);

        return m_Gpu.Memory.Adopt(pointer, (nuint) ((long) column.Length * sizeof(T)), GpuAccess.Shared);
    }
}
