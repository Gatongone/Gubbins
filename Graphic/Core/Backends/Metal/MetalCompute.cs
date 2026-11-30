
namespace Gubbins.Graphic.Metal;

/// <summary>
/// Runs one compute pipeline on a Metal device: a metallib loaded from disk, one function, and a command buffer per
/// dispatch that the CPU waits for.
/// </summary>
/// <remarks>
/// Metal loads its shaders from a file rather than from bytes, so this is the one backend whose kernel is named by a path.
/// The device and the queue belong to the bridge; the library, the function and the pipeline state are this object's.
/// </remarks>
internal sealed unsafe class MetalCompute : IDisposable
{
    private readonly nint m_Device;
    private readonly nint m_Queue;
    private nint m_Library;
    private nint m_Function;
    private nint m_Pipeline;
    private nint m_Pool;
    private nint m_CommandBuffer;
    private nint m_Encoder;
    private string m_Error = string.Empty;
    private bool m_Pending;
    private bool m_Disposed;
    private KernelShape m_Shape = KernelShape.OneReadOneWrite;

    /// <param name="device">The <c>MTLDevice</c> to run on.</param>
    /// <param name="queue">The queue to submit to.</param>
    internal MetalCompute(nint device, nint queue)
    {
        m_Device = device;
        m_Queue = queue;
    }

    /// <summary>
    /// Gets the text Metal gave for the last pipeline that was refused, which is empty when the last one loaded.
    /// </summary>
    internal string LastError => m_Error;

    /// <summary>
    /// Loads a kernel from a metallib.
    /// </summary>
    /// <param name="path">The file the library is loaded from.</param>
    /// <param name="function">The kernel function to run.</param>
    /// <returns><see langword="true"/> if the pipeline state was created.</returns>
    internal bool SetPipeline(string path, string function, KernelShape shape)
    {
        m_Shape = shape;
        if (m_Disposed || path.Length == 0 || function.Length == 0)
        {
            return false;
        }

        var library = MetalApi.NewLibraryWithFile(m_Device, path, out var error);

        // Only the library is owned here; the error text is a managed copy.
        m_Error = error;

        return SetPipeline(library, function);
    }

    /// <summary>
    /// Creates the pipeline state from a library.
    /// </summary>
    /// <param name="library">The <c>MTLLibrary</c> that holds the kernel.</param>
    /// <param name="function">The kernel function to run.</param>
    /// <returns><see langword="true"/> if the pipeline state was created.</returns>
    private bool SetPipeline(nint library, string function)
    {
        if (m_Disposed || library == 0 || function.Length == 0)
        {
            return false;
        }

        m_Library = library;

        var entry = MetalApi.NewFunction(library, function);

        if (entry == 0)
        {
            return false;
        }

        m_Function = entry;

        var pipeline = MetalApi.NewComputePipelineState(m_Device, entry, out var error);
        m_Error = error;

        if (pipeline == 0)
        {
            return false;
        }

        m_Pipeline = pipeline;
        return true;
    }

    /// <summary>
    /// Compiles a kernel from Metal Shading Language source.
    /// </summary>
    /// <param name="source">The source.</param>
    /// <param name="function">The function to run.</param>
    /// <param name="shape">The bindings the kernel declares, which is the layout a dispatch binds.</param>
    /// <returns><see langword="true"/> if the pipeline state was created.</returns>
    internal bool SetPipelineFromSource(string source, string function, KernelShape shape)
    {
        // The source is one of the two forms Metal loads, and it is the one a machine without the platform toolchain has,
        // so it keeps the shape the same way the metallib path does: a kernel with more than the two buffers this layer
        // started with would otherwise be dispatched against the layout of the shape it did not ask for.
        m_Shape = shape;

        if (m_Disposed || source.Length == 0 || function.Length == 0)
        {
            return false;
        }

        var library = MetalApi.NewLibrary(m_Device, source, out var error);
        m_Error = error;

        return SetPipeline(library, function);
    }

    /// <summary>
    /// Runs the loaded pipeline over two buffers, which is the shape a caller with one input and one output has.
    /// </summary>
    /// <param name="sourceBuffer">The block the kernel reads.</param>
    /// <param name="sourceOffset">The offset of that block inside its buffer.</param>
    /// <param name="destinationBuffer">The block the kernel writes.</param>
    /// <param name="destinationOffset">The offset of that block inside its buffer.</param>
    /// <param name="parametersBuffer">The structure the kernel takes, or zero when it takes none.</param>
    /// <param name="parametersOffset">The offset of that structure inside it.</param>
    /// <param name="lengthsBuffer">The <c>MTLBuffer</c> the counts are read from, or zero.</param>
    /// <param name="lengthsOffset">The offset of the counts inside it.</param>
    /// <param name="groups">The number of thread groups on the x axis.</param>
    /// <param name="threadsPerGroup">The threads in a group.</param>
    /// <returns><see langword="true"/> if the dispatch ran to completion.</returns>
    internal bool Dispatch(nint sourceBuffer, nuint sourceOffset, nint destinationBuffer, nuint destinationOffset, nint parametersBuffer, nuint parametersOffset, nint lengthsBuffer, nuint lengthsOffset, uint groups, uint threadsPerGroup)
        => Dispatch(
            stackalloc nint[] { sourceBuffer, destinationBuffer },
            stackalloc nuint[] { sourceOffset, destinationOffset },
            parametersBuffer, parametersOffset, lengthsBuffer, lengthsOffset, groups, threadsPerGroup);

    /// <summary>
    /// Runs the loaded pipeline over two buffers.
    /// </summary>
    /// <param name="sourceBuffer">The <c>MTLBuffer</c> the shader reads.</param>
    /// <param name="sourceOffset">The offset of the input inside it.</param>
    /// <param name="destinationBuffer">The <c>MTLBuffer</c> the shader writes.</param>
    /// <param name="destinationOffset">The offset of the output inside it.</param>
    /// <param name="parametersBuffer">The <c>MTLBuffer</c> that carries the structure the kernel takes, or zero when it takes none.</param>
    /// <param name="parametersOffset">The offset of that structure inside it.</param>
    /// <param name="lengthsBuffer">The <c>MTLBuffer</c> the lengths are read from, or zero to bind the input again.</param>
    /// <param name="lengthsOffset">The offset of the lengths inside it.</param>
    /// <param name="groups">The number of thread groups on the x axis.</param>
    /// <param name="threadsPerGroup">The threads in a group.</param>
    /// <returns><see langword="true"/> if the dispatch ran to completion.</returns>
    internal bool Dispatch(ReadOnlySpan<nint> buffers, ReadOnlySpan<nuint> offsets, nint parametersBuffer, nuint parametersOffset, nint lengthsBuffer, nuint lengthsOffset, uint groups, uint threadsPerGroup)
    {
        if (m_Disposed || m_Pipeline == 0 || buffers.Length != m_Shape.Buffers || groups == 0 || threadsPerGroup == 0)
        {
            return false;
        }

        // Metal returns the command buffer and the encoder autoreleased, so the submission is recorded inside a pool of
        // its own, which stays open until the dispatches recorded into it are committed.
        if (!m_Pending)
        {
            m_Pool = MetalApi.PushAutoreleasePool();
            m_CommandBuffer = MetalApi.Send(m_Queue, "commandBuffer");

            if (m_CommandBuffer == 0)
            {
                MetalApi.PopAutoreleasePool(m_Pool);
                m_Pool = 0;
                return false;
            }

            m_Encoder = MetalApi.ComputeCommandEncoder(m_CommandBuffer);

            if (m_Encoder == 0)
            {
                MetalApi.PopAutoreleasePool(m_Pool);
                m_Pool = 0;
                m_CommandBuffer = 0;
                return false;
            }

            MetalApi.SetComputePipelineState(m_Encoder, m_Pipeline);
            m_Pending = true;
        }

        for (var index = 0; index < buffers.Length; index++)
        {
            MetalApi.SetBuffer(m_Encoder, buffers[index], offsets[index], (nuint)index);
        }

        // The structure a kernel takes and the counts are bound after the buffers, at the slots the shape gives.
        if (m_Shape.HasParameters && parametersBuffer != 0)
        {
            MetalApi.SetBuffer(m_Encoder, parametersBuffer, parametersOffset, (nuint)m_Shape.ParametersBinding);
        }

        if (lengthsBuffer != 0)
        {
            MetalApi.SetBuffer(m_Encoder, lengthsBuffer, lengthsOffset, (nuint)m_Shape.LengthsBinding);
        }

        var threadgroups = new MetalSize { Width = groups, Height = 1, Depth = 1 };
        var threads = new MetalSize { Width = threadsPerGroup, Height = 1, Depth = 1 };
        MetalApi.DispatchThreadgroups(m_Encoder, threadgroups, threads);

        return true;
    }

    /// <summary>
    /// Commits the command buffer the dispatches were recorded into and waits for it, which is what makes their writes
    /// readable.
    /// </summary>
    /// <returns><see langword="true"/> when nothing failed.</returns>
    /// <remarks>
    /// One encoder takes a whole frame's worth of dispatches, so the command buffer is committed and waited for once per
    /// frame rather than once per dispatch.
    /// </remarks>
    internal bool Submit()
    {
        if (!m_Pending)
        {
            return true;
        }

        var encoder = m_Encoder;
        var commandBuffer = m_CommandBuffer;
        var pool = m_Pool;

        m_Encoder = 0;
        m_CommandBuffer = 0;
        m_Pool = 0;
        m_Pending = false;

        try
        {
            // The encoder has to be closed before the buffer is committed, and the wait is what makes the write visible.
            MetalApi.Send(encoder, "endEncoding");
            MetalApi.Send(commandBuffer, "commit");
            MetalApi.Send(commandBuffer, "waitUntilCompleted");
            return true;
        }
        finally
        {
            MetalApi.PopAutoreleasePool(pool);
        }
    }

    /// <summary>
    /// Releases the pipeline state, the function and the library.
    /// </summary>
    public void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        Submit();
        m_Disposed = true;

        if (m_Pipeline != 0)
        {
            MetalApi.Release(m_Pipeline);
        }

        if (m_Function != 0)
        {
            MetalApi.Release(m_Function);
        }

        if (m_Library != 0)
        {
            MetalApi.Release(m_Library);
        }
    }
}