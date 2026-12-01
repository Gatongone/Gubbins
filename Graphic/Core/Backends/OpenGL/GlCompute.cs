
namespace Gubbins.Graphic;

/// <summary>
/// Runs one compute pipeline on an OpenGL context: a GLSL program bound to the shader storage buffers its kernel declares,
/// the structure it may take and the block of element counts, dispatched, then waited for with <c>glFinish</c>.
/// </summary>
/// <remarks>
/// OpenGL has no bytecode this layer loads, so the kernel is GLSL source. The buffers are the same persistent mappings the
/// bridge hands out, which is what makes the dispatch read the block the CPU wrote.
/// </remarks>
internal sealed unsafe class GlCompute : IDisposable
{
    private const uint ComputeShader = 0x91B9;
    private const uint ShaderStorageBuffer = 0x90D2;
    private const uint CompileStatus = 0x8B81;
    private const uint LinkStatus = 0x8B82;
    private const uint AllBarrierBits = 0xFFFFFFFF;

    private readonly GlEntryPoints m_Api;
    private uint m_Program;
    private bool m_Pending;
    private bool m_Disposed;
    private KernelShape m_Shape = KernelShape.OneReadOneWrite;

    /// <param name="api">The entry points of the current context.</param>
    internal GlCompute(GlEntryPoints api)
    {
        m_Api = api;
    }

    /// <summary>
    /// Compiles and links a compute program.
    /// </summary>
    /// <param name="source">The GLSL source.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
    /// <returns><see langword="true"/> if the program linked.</returns>
    internal bool SetPipeline(string source, KernelShape shape)
    {
        m_Shape = shape;
        if (m_Disposed || source.Length == 0)
        {
            return false;
        }

        var shader = m_Api.CreateShader(ComputeShader);
        var text = System.Runtime.InteropServices.Marshal.StringToHGlobalAnsi(source);
        var pointer = (byte*)text;
        var length = source.Length;
        m_Api.ShaderSource(shader, 1, &pointer, &length);
        System.Runtime.InteropServices.Marshal.FreeHGlobal(text);
        m_Api.CompileShader(shader);

        var status = 0;
        m_Api.GetShaderiv(shader, CompileStatus, &status);

        if (status == 0)
        {
            var log = stackalloc byte[1024];
            var written = 0;
            m_Api.GetShaderInfoLog(shader, 1024, &written, log);
            return false;
        }

        var program = m_Api.CreateProgram();
        m_Api.AttachShader(program, shader);
        m_Api.LinkProgram(program);
        m_Api.GetProgramiv(program, LinkStatus, &status);

        if (status == 0)
        {
            return false;
        }

        m_Program = program;
        return true;
    }

    /// <summary>
    /// Runs the program over two buffers.
    /// </summary>
    /// <param name="sourceBuffer">The buffer bound to binding 0.</param>
    /// <param name="sourceOffset">The offset of the input inside it.</param>
    /// <param name="sourceSize">The size of the input.</param>
    /// <param name="destinationBuffer">The buffer bound to binding 1.</param>
    /// <param name="destinationOffset">The offset of the output inside it.</param>
    /// <param name="destinationSize">The size of the output.</param>
    /// <param name="parametersBuffer">The buffer bound after the buffers, which carries the structure a kernel takes, or zero when it takes none.</param>
    /// <param name="parametersOffset">The offset of that structure inside it.</param>
    /// <param name="parametersSize">The size of that structure.</param>
    /// <param name="lengthsBuffer">The buffer bound after the buffers, or zero to reuse the input.</param>
    /// <param name="lengthsOffset">The offset of the lengths inside it.</param>
    /// <param name="lengthsSize">The size of the lengths.</param>
    /// <param name="groups">The number of thread groups on the x axis.</param>
    /// <returns><see langword="true"/> if the dispatch completed.</returns>
    /// <remarks>
    /// The blocks of one segment share a buffer, so every binding is a range and never the whole buffer: binding the
    /// whole buffer would make every block read and write the words at the start of the segment instead of its own.
    /// </remarks>
    /// <summary>
    /// Runs the loaded program over two buffers, which is the shape a caller with one input and one output has.
    /// </summary>
    /// <param name="sourceBuffer">The buffer of the block the kernel reads.</param>
    /// <param name="sourceOffset">The offset of the block inside its buffer.</param>
    /// <param name="sourceSize">The size of the block.</param>
    /// <param name="destinationBuffer">The buffer of the block the kernel writes.</param>
    /// <param name="destinationOffset">The offset of the block inside its buffer.</param>
    /// <param name="destinationSize">The size of the block.</param>
    /// <param name="parametersBuffer">The buffer of the structure, or zero when the kernel takes none.</param>
    /// <param name="parametersOffset">The offset of the structure.</param>
    /// <param name="parametersSize">The size of the structure.</param>
    /// <param name="lengthsBuffer">The buffer of the counts, or zero when the kernel takes none.</param>
    /// <param name="lengthsOffset">The offset of the counts.</param>
    /// <param name="lengthsSize">The size of the counts.</param>
    /// <param name="groups">The number of thread groups on the x axis.</param>
    /// <returns><see langword="true"/> if the dispatch completed.</returns>
    internal bool Dispatch(uint sourceBuffer, ulong sourceOffset, ulong sourceSize, uint destinationBuffer, ulong destinationOffset, ulong destinationSize, uint parametersBuffer, ulong parametersOffset, ulong parametersSize, uint lengthsBuffer, ulong lengthsOffset, ulong lengthsSize, uint groups)
        => Dispatch(
            stackalloc uint[] { sourceBuffer, destinationBuffer },
            stackalloc ulong[] { sourceOffset, destinationOffset },
            stackalloc ulong[] { sourceSize, destinationSize },
            parametersBuffer, parametersOffset, parametersSize, lengthsBuffer, lengthsOffset, lengthsSize, groups);

    /// <summary>
    /// Runs the loaded program over the buffers of one dispatch.
    /// </summary>
    /// <param name="buffers">The buffer of every data block, in binding order.</param>
    /// <param name="offsets">The offset of every data block inside its buffer.</param>
    /// <param name="sizes">The size of every data block.</param>
    /// <param name="parametersBuffer">The buffer of the structure, or zero when the kernel takes none.</param>
    /// <param name="parametersOffset">The offset of the structure.</param>
    /// <param name="parametersSize">The size of the structure.</param>
    /// <param name="lengthsBuffer">The buffer of the counts, or zero when the kernel takes none.</param>
    /// <param name="lengthsOffset">The offset of the counts.</param>
    /// <param name="lengthsSize">The size of the counts.</param>
    /// <param name="groups">The number of thread groups on the x axis.</param>
    /// <returns><see langword="true"/> if the dispatch completed.</returns>
    /// <remarks>Every binding is a range rather than the whole buffer, because the blocks of one segment share a buffer.</remarks>
    internal bool Dispatch(ReadOnlySpan<uint> buffers, ReadOnlySpan<ulong> offsets, ReadOnlySpan<ulong> sizes, uint parametersBuffer, ulong parametersOffset, ulong parametersSize, uint lengthsBuffer, ulong lengthsOffset, ulong lengthsSize, uint groups)
    {
        if (m_Disposed || m_Program == 0 || buffers.Length != m_Shape.Buffers || groups == 0)
        {
            return false;
        }

        m_Api.UseProgram(m_Program);

        for (var index = 0; index < buffers.Length; index++)
        {
            m_Api.BindBufferRange(ShaderStorageBuffer, (uint) index, buffers[index], (nint) offsets[index], (nint) sizes[index]);
        }

        if (m_Shape.HasParameters && parametersBuffer != 0)
        {
            m_Api.BindBufferRange(ShaderStorageBuffer, (uint) m_Shape.ParametersBinding, parametersBuffer, (nint) parametersOffset, (nint) parametersSize);
        }

        if (lengthsBuffer != 0)
        {
            m_Api.BindBufferRange(ShaderStorageBuffer, (uint) m_Shape.LengthsBinding, lengthsBuffer, (nint) lengthsOffset, (nint) lengthsSize);
        }

        m_Api.DispatchCompute(groups, 1, 1);

        // The barrier orders this dispatch against the ones recorded after it, which read what it wrote; it does not wait
        // for them to finish, which is what Submit does.
        m_Api.MemoryBarrier(AllBarrierBits);
        m_Pending = true;
        return true;
    }

    /// <summary>
    /// Waits for the dispatches recorded since the last one of these, which is what makes their writes readable.
    /// </summary>
    /// <returns><see langword="true"/> when nothing failed.</returns>
    /// <remarks>
    /// The commands of a context run in the order they are given, so recording a dispatch needs no submission of its own:
    /// the wait is the only part that has to be separated from it, and it happens once per frame rather than per dispatch.
    /// </remarks>
    internal bool Submit()
    {
        if (m_Disposed || !m_Pending)
        {
            return true;
        }

        m_Pending = false;
        m_Api.Finish();
        return true;
    }

    /// <summary>
    /// Releases the program.
    /// </summary>
    /// <remarks>
    /// The dispatches were already recorded into the context when they were made, so releasing the program only has to
    /// make sure they finished before the program goes away.
    /// </remarks>
    public void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        Submit();
        m_Disposed = true;
        _ = m_Program;
    }
}