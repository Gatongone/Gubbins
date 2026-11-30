
using System.Runtime.InteropServices;

#pragma warning disable CS8500

namespace Gubbins.Graphic;

/// <summary>
/// A CUDA implementation of <see cref="IUnifiedProvider"/>: a segment is one managed allocation, which the driver keeps
/// addressable from the CPU and the device at the same address.
/// </summary>
/// <remarks>
/// Managed memory is the reason CUDA is a backend at all: one allocation, one address, both processors. On a device with
/// its own memory the driver migrates pages on demand, so the synchronization point is what makes a write visible; the
/// reported kind says the two views are coherent, which the driver guarantees once the kernel or the copy has completed.
/// </remarks>
internal sealed unsafe class CudaUnifiedProvider : IUnifiedProvider
{
    /// <summary>
    /// The bookkeeping of one segment: the device pointer and its size.
    /// </summary>
    private struct Arena
    {
        public ulong Pointer;
        public byte* Host;
        public nuint Size;
    }

    private GCHandle m_Self;
    private bool m_Disposed;

    /// <inheritdoc/>
    public nuint Alignment => 256;

    /// <inheritdoc/>
    public nuint MaxSegmentSize => 0;

    /// <inheritdoc/>
    public nuint WorkingSetLimit => 0;

    /// <inheritdoc/>
    public UnifiedProvider GetProvider() => ProviderAdapter<CudaUnifiedProvider>.Create(this, ref m_Self);

    /// <inheritdoc/>
    public void* Alloc(nuint size, nuint alignment, UnifiedMemoryUsage usage, out void* deviceHandle, out ulong deviceAddress, out UnifiedMemoryKind kind)
    {
        ulong pointer = 0;
        byte* host = null;
        var device = usage == UnifiedMemoryUsage.Device;

        if (device)
        {
            CudaApi.Check(CudaApi.cuMemAlloc_v2(out pointer, size), $"cuMemAlloc({size})");
        }
        else
        {
            // Host memory the device is given an address for: the CPU writes the bytes the shader reads, with no copy
            // between them and nothing to flush.
            CudaApi.Check(CudaApi.cuMemHostAlloc(out var pageable, size, CudaApi.HostDeviceMap | CudaApi.HostPortable), $"cuMemHostAlloc({size})");
            CudaApi.Check(CudaApi.cuMemHostGetDevicePointer_v2(out pointer, (void*)pageable, 0), "cuMemHostGetDevicePointer");

            host = (byte*)pageable;
        }

        var arena = (Arena*)NativeInterop.AllocZeroed((nuint)sizeof(Arena));

        if (arena == null)
        {
            CudaApi.Check(host == null ? CudaApi.cuMemFree_v2(pointer) : CudaApi.cuMemFreeHost((nint)host), "cuMemFree");

            throw new OutOfMemoryException($"Unable to allocate {sizeof(Arena)} bytes of bridge bookkeeping.");
        }

        arena->Pointer = pointer;
        arena->Host = host;
        arena->Size = size;

        deviceHandle = arena;
        deviceAddress = pointer;
        kind = device ? UnifiedMemoryKind.Device : UnifiedMemoryKind.SharedCoherent;
        return host;
    }

    /// <inheritdoc/>
    public void Free(void* segment, nuint size, void* deviceHandle)
    {
        var arena = (Arena*)deviceHandle;

        if (arena == null)
        {
            return;
        }

        CudaApi.Check(arena->Host == null
            ? CudaApi.cuMemFree_v2(arena->Pointer)
            : CudaApi.cuMemFreeHost((nint)arena->Host), "cuMemFree");

        NativeInterop.Free(arena);
    }

    /// <inheritdoc/>
    public void Flush(void* ptr, nuint size) { }

    /// <inheritdoc/>
    public void Invalidate(void* ptr, nuint size) { }

    /// <inheritdoc/>
    public bool Copy(in UnifiedMemoryBlock destination, nuint destinationOffset, in UnifiedMemoryBlock source, nuint sourceOffset, nuint size, bool defer)
    {
        var destinationArena = (Arena*)destination.DeviceHandle;
        var sourceArena = (Arena*)source.DeviceHandle;

        if (destinationArena == null || sourceArena == null || size == 0)
        {
            return false;
        }

        CudaApi.cuCtxSynchronize();

        var sourcePointer = sourceArena->Pointer + (ulong)source.Offset + (ulong)sourceOffset;
        var destinationPointer = destinationArena->Pointer + (ulong)destination.Offset + (ulong)destinationOffset;

        if (sourceArena->Host != null && destinationArena->Host != null)
        {
            Buffer.MemoryCopy(sourceArena->Host + source.Offset + sourceOffset, destinationArena->Host + destination.Offset + destinationOffset, (long)size, (long)size);
            return true;
        }

        if (sourceArena->Host != null)
        {
            CudaApi.Check(CudaApi.cuMemcpyHtoD_v2(destinationPointer, sourceArena->Host + source.Offset + sourceOffset, size), "cuMemcpyHtoD");
            return true;
        }

        if (destinationArena->Host != null)
        {
            CudaApi.Check(CudaApi.cuMemcpyDtoH_v2(destinationArena->Host + destination.Offset + destinationOffset, sourcePointer, size), "cuMemcpyDtoH");
            return true;
        }

        CudaApi.Check(CudaApi.cuMemcpyDtoD_v2(destinationPointer, sourcePointer, size), "cuMemcpyDtoD");
        return true;
    }

    /// <inheritdoc/>
    public bool Submit() => true;

    /// <inheritdoc/>
    public bool Wait()
    {
        CudaApi.Check(CudaApi.cuCtxSynchronize(), "cuCtxSynchronize");
        return true;
    }

    /// <inheritdoc/>
    public bool SetResidency(in UnifiedMemoryBlock block, UnifiedMemoryResidency residency) => false;

    /// <summary>
    /// Gets the device pointer of a block, for a kernel argument.
    /// </summary>
    /// <param name="block">The block to describe.</param>
    /// <param name="pointer">When the method returns, the device pointer.</param>
    /// <returns><see langword="true"/> if the block belongs to this bridge.</returns>
    internal bool TryGetPointer(in UnifiedMemoryBlock block, out ulong pointer)
    {
        var arena = (Arena*)block.DeviceHandle;

        if (arena == null)
        {
            pointer = 0;
            return false;
        }

        pointer = arena->Pointer + (ulong)block.Offset;
        return true;
    }

    /// <summary>
    /// Releases the handle that roots this bridge.
    /// </summary>
    public void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        m_Disposed = true;

        if (m_Self.IsAllocated)
        {
            m_Self.Free();
        }
    }
}

/// <summary>
/// A CUDA device this library created and owns: the context and the bridge that allocates on it.
/// </summary>
internal sealed class CudaDevice : IDisposable
{
    private readonly nint m_Context;

    private CudaDevice(nint context)
    {
        m_Context = context;
        Provider = new CudaUnifiedProvider();
    }

    /// <summary>
    /// Gets the bridge that allocates on this device.
    /// </summary>
    internal CudaUnifiedProvider Provider { get; }

    /// <summary>
    /// Gets a value indicating whether the CUDA driver is present on this machine.
    /// </summary>
    internal static bool IsAvailable => NativeInterop.IsWindows || NativeInterop.IsLinux;

    /// <summary>
    /// Creates a context on the first device.
    /// </summary>
    /// <param name="created">When the method returns, the device, or <see langword="null"/> when creation failed.</param>
    /// <returns><see langword="true"/> if a context was created.</returns>
    internal static bool TryCreate(out CudaDevice? created)
    {
        created = null;

        if (!IsAvailable)
        {
            return false;
        }

        try
        {
            CudaApi.Check(CudaApi.cuInit(0), "cuInit");
            CudaApi.Check(CudaApi.cuDeviceGet(out var device, 0), "cuDeviceGet");
            CudaApi.Check(CudaApi.cuCtxCreate_v2(out var context, 0, device), "cuCtxCreate");
            created = new CudaDevice(context);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Releases the bridge and the context.
    /// </summary>
    public void Dispose()
    {
        Provider.Dispose();
        CudaApi.cuCtxDestroy_v2(m_Context);
    }
}

/// <summary>
/// Runs one CUDA kernel: a PTX module the driver compiles, launched over one device pointer per block the kernel binds:
/// the buffers it declares, the structure it takes when it takes one, and the block that carries their counts.
/// </summary>
internal sealed unsafe class CudaCompute : IDisposable
{
    private nint m_Module;
    private nint m_Function;
    private ulong m_Parameters;
    private nuint m_ParameterSize;
    private KernelShape m_Shape = KernelShape.OneReadOneWrite;
    private bool m_Pending;
    private bool m_Disposed;


    /// <summary>
    /// Loads a kernel from PTX text.
    /// </summary>
    /// <param name="ptx">The PTX source.</param>
    /// <param name="function">The entry point to run.</param>
    /// <param name="shape">The bindings the kernel declares, which is the parameter list its entry point has.</param>
    /// <returns><see langword="true"/> if the module and the function were loaded.</returns>
    internal bool SetPipeline(string ptx, string function, KernelShape shape)
    {
        m_Shape = shape;

        if (m_Disposed || ptx.Length == 0 || function.Length == 0)
        {
            return false;
        }

        var text = Marshal.StringToHGlobalAnsi(ptx);

        try
        {
            CudaApi.Check(CudaApi.cuModuleLoadData(out m_Module, (void*)text), "cuModuleLoadData");
        }
        catch (Exception)
        {
            return false;
        }
        finally
        {
            Marshal.FreeHGlobal(text);
        }

        try
        {
            CudaApi.Check(CudaApi.cuModuleGetFunction(out m_Function, m_Module, function), "cuModuleGetFunction");
        }
        catch (Exception)
        {
            return false;
        }

        // The compiler gives a kernel its buffers through a constant the host fills before the launch, the way the CUDA
        // runtime does; a hand written kernel that takes them as arguments has no such constant and is launched with them.
        var descriptor = System.Text.RegularExpressions.Regex.Match(ptx, @"\.const\s+\.align\s+\d+\s+\.b8\s+([A-Za-z_][A-Za-z0-9_]*)\[(\d+)\]");

        if (descriptor.Success && ulong.TryParse(descriptor.Groups[2].Value, out var size))
        {
            try
            {
                CudaApi.Check(CudaApi.cuModuleGetGlobal_v2(out m_Parameters, out _, m_Module, descriptor.Groups[1].Value), "cuModuleGetGlobal");
                m_ParameterSize = (nuint)size;
            }
            catch (Exception)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Runs the kernel over three blocks of device memory.
    /// </summary>
    /// <param name="source">The device pointer the kernel reads.</param>
    /// <param name="sourceSize">The size of that block, in bytes.</param>
    /// <param name="destination">The device pointer the kernel writes.</param>
    /// <param name="destinationSize">The size of that block, in bytes.</param>
    /// <param name="parameters">The device pointer the structure the kernel takes is read from, or zero when it takes none.</param>
    /// <param name="lengths">The device pointer the lengths are read from the block that carries them.</param>
    /// <param name="lengthsSize">The size of that block, in bytes.</param>
    /// <param name="groups">The number of thread blocks on the x axis.</param>
    /// <param name="threadsPerGroup">The threads in a block.</param>
    /// <returns><see langword="true"/> if the launch completed.</returns>
    /// <summary>
    /// Runs the loaded kernel over two buffers, which is the shape a caller with one input and one output has.
    /// </summary>
    /// <param name="source">The device pointer the kernel reads.</param>
    /// <param name="sourceSize">The size of that block, in bytes.</param>
    /// <param name="destination">The device pointer the kernel writes.</param>
    /// <param name="destinationSize">The size of that block, in bytes.</param>
    /// <param name="parametersAddress">The device pointer the structure the kernel takes is read from, or zero.</param>
    /// <param name="lengths">The device pointer the lengths are read from.</param>
    /// <param name="lengthsSize">The size of that block, in bytes.</param>
    /// <param name="groups">The number of thread blocks on the x axis.</param>
    /// <param name="threadsPerGroup">The threads in a block.</param>
    /// <returns><see langword="true"/> if the launch completed.</returns>
    internal bool Dispatch(ulong source, ulong sourceSize, ulong destination, ulong destinationSize, ulong parametersAddress, ulong lengths, ulong lengthsSize, uint groups, uint threadsPerGroup)
        => Dispatch(
            stackalloc ulong[] { source, destination },
            stackalloc ulong[] { sourceSize, destinationSize },
            parametersAddress, lengths, lengthsSize, groups, threadsPerGroup);

    /// <summary>
    /// Runs the loaded kernel over the buffers it declares.
    /// </summary>
    /// <param name="pointers">The device pointer of every block, in the order the kernel declares them.</param>
    /// <param name="sizes">The size of every block, in bytes.</param>
    /// <param name="parametersAddress">The device pointer the structure the kernel takes is read from, or zero.</param>
    /// <param name="lengths">The device pointer the lengths are read from.</param>
    /// <param name="lengthsSize">The size of that block, in bytes.</param>
    /// <param name="groups">The number of thread blocks on the x axis.</param>
    /// <param name="threadsPerGroup">The threads in a block.</param>
    /// <returns><see langword="true"/> if the launch completed.</returns>
    internal bool Dispatch(ReadOnlySpan<ulong> pointers, ReadOnlySpan<ulong> sizes, ulong parametersAddress, ulong lengths, ulong lengthsSize, uint groups, uint threadsPerGroup)
    {
        if (m_Disposed || m_Function == 0 || groups == 0 || threadsPerGroup == 0 || pointers.Length != sizes.Length || pointers.Length == 0)
        {
            return false;
        }

        void** arguments = null;

        if (m_Parameters != 0)
        {
            // A structured buffer is a pointer and a count, and the kernel is given one pair through the constant the
            // compiler left for it, then the block the counts live in. The count is the size of the block rather than
            // its element count, which bounds every element the kernel can address.
            var descriptors = new ulong[pointers.Length * 2 + 2];
            var slot = 0;

            for (var index = 0; index < pointers.Length; index++)
            {
                descriptors[slot++] = pointers[index];
                descriptors[slot++] = sizes[index];
            }

            descriptors[slot++] = lengths;
            descriptors[slot] = lengthsSize;

            if ((nuint)(descriptors.Length * sizeof(ulong)) > m_ParameterSize)
            {
                return false;
            }

            fixed (ulong* pinned = descriptors)
            {
                if (CudaApi.cuMemcpyHtoD_v2(m_Parameters, pinned, m_ParameterSize) != 0)
                {
                    return false;
                }
            }

            if (CudaApi.cuLaunchKernel(m_Function, groups, 1, 1, threadsPerGroup, 1, 1, 0, 0, null, null) != 0)
            {
                return false;
            }

            m_Pending = true;
            return true;
        }

        // A kernel whose PTX takes its blocks as arguments has no constant to fill, so the pointers are passed in the
        // order the entry point declares them: the buffers, the structure when the kernel takes one, and the block the
        // counts live in last.
        if (m_Shape.HasParameters && parametersAddress == 0)
        {
            // The entry point declares the structure, so a launch without it would differ from its parameter list.
            return false;
        }

        var withParameters = m_Shape.HasParameters;
        var values = new ulong[pointers.Length + 1 + (withParameters ? 1 : 0)];

        for (var index = 0; index < pointers.Length; index++)
        {
            values[index] = pointers[index];
        }

        if (withParameters)
        {
            values[pointers.Length] = parametersAddress;
        }

        values[values.Length - 1] = lengths;

        fixed (ulong* pinned = values)
        {
            var list = stackalloc void*[values.Length];

            for (var index = 0; index < values.Length; index++)
            {
                list[index] = pinned + index;
            }

            arguments = list;

            if (CudaApi.cuLaunchKernel(m_Function, groups, 1, 1, threadsPerGroup, 1, 1, 0, 0, arguments, null) != 0)
            {
                return false;
            }
        }

        m_Pending = true;
        return true;
    }

    /// <summary>
    /// Waits for the launches recorded since the last one of these, which is what makes their writes readable.
    /// </summary>
    /// <returns><see langword="true"/> when every launch finished.</returns>
    /// <remarks>
    /// A launch is queued as soon as it is made and the driver runs what it was given in order, so the wait is the part
    /// that belongs to the end of a frame rather than to each dispatch.
    /// </remarks>
    internal bool Submit()
    {
        if (m_Disposed || !m_Pending)
        {
            return true;
        }

        m_Pending = false;
        return CudaApi.cuCtxSynchronize() == 0;
    }

    /// <summary>
    /// Releases the module.
    /// </summary>
    public void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        Submit();
        m_Disposed = true;

        if (m_Module != 0)
        {
            CudaApi.cuModuleUnload(m_Module);
        }
    }
}