using System.Runtime.InteropServices;

namespace Gubbins.Graphic;

/// <summary>
/// A kernel loaded on a <see cref="Gpu"/>, with the dispatch a caller makes over typed buffers.
/// </summary>
/// <remarks>
/// <para>
/// The type is what the generated entry point of a <c>[GpuKernel]</c> method dispatches through. It knows the artifact it
/// was loaded from, how many threads a group of it has, and how to turn the two buffers of a call into the bindings the
/// backend expects, including the block that carries their element counts.
/// </para>
/// <para>
/// <see cref="Run"/> waits for the dispatch to finish, which is what makes the destination readable when it returns.
/// <see cref="Dispatch"/> records the same work without waiting, for a caller that submits a frame's worth of kernels and
/// synchronizes once.
/// </para>
/// </remarks>
public sealed class Kernel
{
    /// <summary>
    /// The size of the block that carries the element counts of the buffers.
    /// </summary>
    private const int LengthsSize = 16;

    private readonly Gpu m_Gpu;
    private readonly GpuKernel m_Program;
    private bool m_Disposed;

    /// <param name="gpu">The layer the kernel runs on.</param>
    /// <param name="name">The kernel name, which is the file name of its artifact.</param>
    /// <param name="program">The pipeline that was loaded for this device.</param>
    /// <param name="threadsPerGroup">The threads in a group the kernel was written for.</param>
    internal Kernel(Gpu gpu, string name, GpuKernel program, int threadsPerGroup, KernelShape shape = default)
    {
        if (threadsPerGroup < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(threadsPerGroup), threadsPerGroup, "A group has at least one thread.");
        }

        m_Gpu = gpu;
        m_Program = program;
        Name = name;
        ThreadsPerGroup = threadsPerGroup;
        Shape = shape;
    }

    /// <summary>
    /// Gets the name the kernel was loaded under.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the number of threads in a group of the kernel.
    /// </summary>
    public int ThreadsPerGroup { get; }

    /// <summary>
    /// Gets the bindings the kernel declares.
    /// </summary>
    public KernelShape Shape { get; }

    /// <summary>
    /// Runs the kernel over two buffers and waits for it to finish.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Run(GpuBuffer source, GpuBuffer target)
    {
        Dispatch(source, target);
        m_Gpu.Synchronize();
    }

    /// <summary>
    /// Runs the kernel over two buffers, over a number of groups the caller chooses, and waits for it to finish.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Run(GpuBuffer source, GpuBuffer target, uint groups)
    {
        Dispatch(source, target, groups);
        m_Gpu.Synchronize();
    }

    /// <summary>
    /// Runs a kernel that takes a structure as one value, and waits for it to finish.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="parameters">The block that holds the structure, which is one element of the type the kernel declares.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Run(GpuBuffer source, GpuBuffer target, GpuBuffer parameters)
    {
        Dispatch(source, target, parameters);
        m_Gpu.Synchronize();
    }

    /// <summary>
    /// Runs a kernel that takes a structure as one value, over a number of groups the caller chooses, and waits.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="parameters">The block that holds the structure, which is one element of the type the kernel declares.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Run(GpuBuffer source, GpuBuffer target, GpuBuffer parameters, uint groups)
    {
        Dispatch(source, target, parameters, groups);
        m_Gpu.Synchronize();
    }

    /// <summary>
    /// Records the kernel over two buffers without waiting, for a caller that synchronizes once per frame.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Dispatch(GpuBuffer source, GpuBuffer target) => Dispatch(source, target, Groups(source));

    /// <summary>
    /// Records a kernel that takes a structure as one value, without waiting.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="parameters">The block that holds the structure, which is one element of the type the kernel declares.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Dispatch(GpuBuffer source, GpuBuffer target, GpuBuffer parameters) => Dispatch(source, target, parameters, Groups(source));

    /// <summary>
    /// Records the kernel over two buffers, over a number of groups the caller chooses, without waiting.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Dispatch(GpuBuffer source, GpuBuffer target, uint groups) => Dispatch(source, target, (GpuBlock?)null, groups);

    /// <summary>
    /// Records a kernel that takes a structure as one value, over a number of groups the caller chooses, without waiting.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="parameters">The block that holds the structure, which is one element of the type the kernel declares.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Dispatch(GpuBuffer source, GpuBuffer target, GpuBuffer parameters, uint groups)
    {
        if (parameters is null)
        {
            throw new ArgumentNullException(nameof(parameters));
        }

        Dispatch(source, target, parameters.Block, groups);
    }

    /// <summary>
    /// Records the kernel over two buffers and the block of a structure, without waiting.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="parameters">The block that holds the structure, or <see langword="null"/> when the kernel takes none.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    private void Dispatch(GpuBuffer source, GpuBuffer target, GpuBlock? parameters, uint groups)
    {
        if (m_Disposed)
        {
            throw new ObjectDisposedException(nameof(Kernel));
        }

        if (source is null || target is null)
        {
            throw new ArgumentNullException(source is null ? nameof(source) : nameof(target));
        }

        if (groups == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(groups), groups, "A dispatch runs at least one group.");
        }

        var memory = m_Gpu.Memory;
        var lengths = memory.Allocate(LengthsSize, GpuAccess.Shared);

        try
        {
            var counts = new uint[] { (uint) source.Length, (uint) target.Length, 0, 0 };
            memory.Upload(lengths, MemoryMarshal.AsBytes(counts.AsSpan()));

            if (!m_Program.TryDispatch(source.Block, target.Block, groups, lengths, parameters))
            {
                throw new GpuExecutionException($"The kernel '{Name}' did not run.");
            }

            target.MarkWrittenByGpu();
        }
        finally
        {
            memory.Release(lengths);
        }
    }

    /// <summary>
    /// Records a dispatch over two blocks the caller owns and marks the destination as the device's.
    /// </summary>
    /// <param name="source">The block the kernel reads.</param>
    /// <param name="sourceCount">The number of elements the kernel may read from it.</param>
    /// <param name="target">The block the kernel writes.</param>
    /// <param name="targetCount">The number of elements the kernel may write to it.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    /// <remarks>
    /// This is the entry point for a caller that already holds device memory instead of a buffer this layer allocated:
    /// the entity projection binds adopted component columns with it, so the bytes the ECS wrote are dispatched over
    /// without being copied anywhere first.
    /// </remarks>
    internal void Dispatch(GpuBlock source, int sourceCount, GpuBlock target, int targetCount, uint groups, GpuBlock? parameters = null)
    {
        var memory = m_Gpu.Memory;
        var lengths = memory.Allocate(LengthsSize, GpuAccess.Shared);

        try
        {
            Dispatch(source, sourceCount, target, targetCount, groups, parameters, lengths);
        }
        finally
        {
            memory.Release(lengths);
        }
    }

    /// <summary>
    /// Records a dispatch over two blocks, writing the element counts into a block the caller owns.
    /// </summary>
    /// <param name="source">The block the kernel reads.</param>
    /// <param name="sourceCount">The number of elements the kernel may read from it.</param>
    /// <param name="target">The block the kernel writes.</param>
    /// <param name="targetCount">The number of elements the kernel may write to it.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <param name="lengths">The block the counts are written into.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    /// <remarks>
    /// A pass over several chunks reuses one counts block, so the per chunk cost is the upload and not an allocation.
    /// </remarks>
    internal void Dispatch(GpuBlock source, int sourceCount, GpuBlock target, int targetCount, uint groups, GpuBlock? parameters, GpuBlock lengths)
    {
        if (m_Disposed)
        {
            throw new ObjectDisposedException(nameof(Kernel));
        }

        if (source is null || target is null)
        {
            throw new ArgumentNullException(source is null ? nameof(source) : nameof(target));
        }

        if (lengths is null)
        {
            throw new ArgumentNullException(nameof(lengths));
        }

        if (groups == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(groups), groups, "A dispatch runs at least one group.");
        }

        if (sourceCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceCount), sourceCount, "The kernel reads a non negative number of elements.");
        }

        if (targetCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetCount), targetCount, "The kernel writes a non negative number of elements.");
        }

        var memory = m_Gpu.Memory;
        var counts = new uint[] { (uint) sourceCount, (uint) targetCount, 0, 0 };
        memory.Upload(lengths, MemoryMarshal.AsBytes(counts.AsSpan()));

        if (!m_Program.TryDispatch(source, target, groups, lengths, parameters))
        {
            throw new GpuExecutionException($"The kernel '{Name}' did not run.");
        }

        memory.MarkWrittenByGpu(target);
    }

    /// <summary>
    /// Runs the kernel over the buffers it declares, and waits for it to finish.
    /// </summary>
    /// <param name="buffers">The buffers, in the order the kernel declares them.</param>
    /// <param name="parameters">The buffer of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Run(GpuBuffer[] buffers, GpuBuffer? parameters = null)
    {
        Dispatch(buffers, parameters);
        m_Gpu.Synchronize();
    }

    /// <summary>
    /// Records a dispatch over the buffers a kernel declares, without waiting.
    /// </summary>
    /// <param name="buffers">The buffers, in the order the kernel declares them.</param>
    /// <param name="parameters">The buffer of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Dispatch(GpuBuffer[] buffers, GpuBuffer? parameters = null)
    {
        if (buffers is null)
        {
            throw new ArgumentNullException(nameof(buffers));
        }

        if (buffers.Length == 0)
        {
            throw new ArgumentException("A dispatch runs over at least one buffer.", nameof(buffers));
        }

        var blocks = new GpuBlock[buffers.Length];
        var counts = new int[buffers.Length];
        var length = 1;

        for (var index = 0; index < buffers.Length; index++)
        {
            if (buffers[index] is null)
            {
                throw new ArgumentNullException(nameof(buffers), "A buffer is null.");
            }

            blocks[index] = buffers[index].Block;
            counts[index] = buffers[index].Length;
            length = Math.Max(length, buffers[index].Length);
        }

        var memory = m_Gpu.Memory;
        var lengths = memory.Allocate(LengthsSize, GpuAccess.Shared);

        try
        {
            var groups = (uint) ((length + ThreadsPerGroup - 1) / ThreadsPerGroup);
            Dispatch(blocks, counts, groups, parameters?.Block, lengths);
        }
        finally
        {
            memory.Release(lengths);
        }
    }

    /// <summary>
    /// Records a dispatch over the buffers a kernel declares, writing one element count per buffer into a block the
    /// caller owns.
    /// </summary>
    /// <param name="blocks">The blocks, in the order the kernel declares them.</param>
    /// <param name="counts">The element count of every block, in the same order.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <param name="lengths">The block the counts are written into.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    internal void Dispatch(GpuBlock[] blocks, int[] counts, uint groups, GpuBlock? parameters, GpuBlock lengths)
    {
        if (m_Disposed)
        {
            throw new ObjectDisposedException(nameof(Kernel));
        }

        if (blocks is null)
        {
            throw new ArgumentNullException(nameof(blocks));
        }

        if (counts is null || counts.Length != blocks.Length)
        {
            throw new ArgumentException("Every block takes one element count.", nameof(counts));
        }

        if (groups == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(groups), groups, "A dispatch runs at least one group.");
        }

        var memory = m_Gpu.Memory;
        var values = new uint[4];

        for (var index = 0; index < blocks.Length && index < values.Length; index++)
        {
            values[index] = (uint) counts[index];
        }

        memory.Upload(lengths, MemoryMarshal.AsBytes(values.AsSpan()));

        if (!m_Program.TryDispatchMany(blocks, groups, lengths, parameters))
        {
            throw new GpuExecutionException($"The kernel '{Name}' did not run.");
        }

        memory.MarkWrittenByGpu(blocks[blocks.Length - 1]);
    }

    /// <summary>
    /// Releases the pipeline.
    /// </summary>
    internal void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        m_Disposed = true;
        m_Program.Dispose();
    }

    /// <summary>
    /// Computes the number of groups an element count covers.
    /// </summary>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <returns>The number of groups on the x axis.</returns>
    private uint Groups(GpuBuffer source)
    {
        var groups = ((long) source.Length + ThreadsPerGroup - 1) / ThreadsPerGroup;

        return groups <= 0 ? 0 : (uint) groups;
    }
}