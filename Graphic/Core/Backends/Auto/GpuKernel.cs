
using System.ComponentModel;
using Gubbins.Graphic.D3D12;
using Gubbins.Graphic;
using Gubbins.Graphic.Metal;

namespace Gubbins.Graphic;

/// <summary>
/// A compute pipeline loaded on a <see cref="GpuDevice"/>, with the block bindings a kernel declares: the buffers it
/// reads and writes, the structure it may take as one value, and the block that carries their element counts.
/// </summary>
/// <remarks>
/// The caller never names a graphics API: the kernel dispatches through whichever backend <see cref="GpuDevice.TryCreate"/>
/// selected, and the output block is written by the device, so it is marked with
/// <see cref="GpuMemory.MarkWrittenByGpu"/> and is only readable after a synchronization point.
/// <para>
/// This is the primitive layer. The surface a program uses is <see cref="Kernel"/>, which the typed entry point the source
/// generator writes beside a <c>[Pass]</c> method calls; this type is hidden from completion for that reason.
/// </para>
/// </remarks>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class GpuKernel : IDisposable
{
    private readonly GpuDevice m_Device;
    private readonly KernelShape m_Shape;
    private bool m_Queued;
    private readonly D3D12Compute? m_D3D12;
    private readonly VulkanCompute? m_Vulkan;
    private readonly MetalCompute? m_Metal;
    private readonly GlCompute? m_OpenGL;
    private readonly CudaCompute? m_Cuda;
    /// <summary>
    /// The name the kernel compiler gives every kernel, which is how each backend finds it in the artifact.
    /// </summary>
    public const string KernelEntryPoint = "gubbins_main";

    private bool m_Disposed;

    /// <summary>
    /// The size of the block the pair overloads carry the element counts in, which is the four the two buffer shape has
    /// always had. A dispatch over more buffers carries its own block, sized by the shape.
    /// </summary>
    private const ulong LengthsSize = 16;

    /// <summary>
    /// The number of buffers a dispatch walks on the stack, rather than in an array of its own.
    /// </summary>
    private const int StackedBuffers = 16;

    /// <param name="device">The device the kernel was loaded on.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
    /// <param name="d3d12">The D3D12 pipeline, when that is the backend in use.</param>
    /// <param name="vulkan">The Vulkan pipeline, when that is the backend in use.</param>
    /// <param name="metal">The Metal pipeline, when that is the backend in use.</param>
    /// <param name="openGL">The OpenGL pipeline, when that is the backend in use.</param>
    /// <param name="cuda">The CUDA pipeline, when that is the backend in use.</param>
    private GpuKernel(GpuDevice device, KernelShape shape, D3D12Compute? d3d12, VulkanCompute? vulkan, MetalCompute? metal, GlCompute? openGL, CudaCompute? cuda)
    {
        m_Device = device;
        m_Shape = shape;
        m_D3D12 = d3d12;
        m_Vulkan = vulkan;
        m_Metal = metal;
        m_OpenGL = openGL;
        m_Cuda = cuda;
    }

    /// <summary>
    /// Loads a kernel from bytecode.
    /// </summary>
    /// <param name="device">The device to load it on.</param>
    /// <param name="bytecode">The compiled shader for that device's backend: SPIR-V on Vulkan.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
    /// <returns>The kernel, or <see langword="null"/> when the backend has no compute path yet or refused the pipeline.</returns>
    public static GpuKernel? Load(GpuDevice device, ReadOnlySpan<byte> bytecode, KernelShape shape = default)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        if (device.Backend is D3D12Device d3d12)
        {
            var compute = new D3D12Compute(d3d12.Handle);

            if (!compute.SetPipeline(bytecode, shape))
            {
                compute.Dispose();
                return null;
            }

            return new GpuKernel(device, shape, compute, null, null, null, null);
        }

        if (device.Backend is VulkanDevice vulkan)
        {
            var compute = new VulkanCompute(vulkan.Handle, vulkan.Queue, vulkan.QueueFamily);

            if (!compute.SetPipeline(bytecode, shape))
            {
                compute.Dispose();
                return null;
            }

            return new GpuKernel(device, shape, null, compute, null, null, null);
        }

        return null;
    }

    /// <summary>
    /// Loads a kernel from a directory that holds it for every backend.
    /// </summary>
    /// <param name="device">The device to load it on.</param>
    /// <param name="directory">The directory that holds the artifacts.</param>
    /// <param name="name">The kernel name, which is the file name without its extension.</param>
    /// <param name="entryPoint">The function to run, for the backends that resolve one by name.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
    /// <returns>The kernel, or <see langword="null"/> when the artifact for this backend is missing or refused.</returns>
    /// <remarks>
    /// The artifact that is loaded is chosen from the backend the device selected: <c>hlsl</c> for D3D12, which the
    /// system's own compiler turns into bytecode here, <c>spv</c> for Vulkan, <c>comp</c> for OpenGL, <c>metallib</c> or
    /// the <c>metal</c> source it was built from for Metal, and <c>ptx</c> for CUDA. A caller that ships them all has one
    /// kernel to maintain and no branch of its own.
    /// </remarks>
    public static GpuKernel? LoadFromDirectory(GpuDevice device, string directory, string name, string entryPoint = KernelEntryPoint, KernelShape shape = default)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        string extension = device.Backend switch
        {
            D3D12Device => ".hlsl",
            VulkanDevice => ".spv",
            GlDevice => ".comp",
            MetalDevice => ".metallib",
            CudaDevice => ".ptx",
            _ => string.Empty
        };

        if (extension.Length == 0)
        {
            return null;
        }

        var path = Path.Combine(directory, name + extension);

        // A metalib is what a build step on the platform produces; the source is what any other machine produces, and
        // Metal compiles it when the pipeline is created.
        if (!File.Exists(path) && device.Backend is MetalDevice)
        {
            path = Path.Combine(directory, name + ".metal");
        }

        return File.Exists(path) ? LoadFromFile(device, path, entryPoint, shape) : null;
    }

    /// <summary>
    /// Loads a kernel from a file, which is the only way Metal takes a shader.
    /// </summary>
    /// <param name="device">The device to load it on.</param>
    /// <param name="path">The shader on disk: a metallib or the source Metal compiles, HLSL for D3D12, and SPIR-V for Vulkan.</param>
    /// <param name="function">The kernel function to run; Metal resolves it by name.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
    /// <returns>The kernel, or <see langword="null"/> when the backend refused it.</returns>
    public static GpuKernel? LoadFromFile(GpuDevice device, string path, string function, KernelShape shape = default)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        if (device.Backend is CudaDevice cuda)
        {
            _ = cuda;
            var compute = new CudaCompute();

            if (!compute.SetPipeline(File.ReadAllText(path), function, shape))
            {
                compute.Dispose();
                return null;
            }

            return new GpuKernel(device, shape, null, null, null, null, compute);
        }

        if (device.Backend is GlDevice openGL)
        {
            var compute = new GlCompute(openGL.EntryPoints);

            if (!compute.SetPipeline(File.ReadAllText(path), shape))
            {
                compute.Dispose();
                return null;
            }

            return new GpuKernel(device, shape, null, null, null, compute, null);
        }

        if (device.Backend is MetalDevice metal)
        {
            var compute = new MetalCompute(metal.Handle, metal.Provider.CommandQueue);
            var compiled = path.EndsWith(".metal", StringComparison.OrdinalIgnoreCase)
                ? compute.SetPipelineFromSource(File.ReadAllText(path), function, shape)
                : compute.SetPipeline(path, function, shape);

            if (!compiled)
            {
                compute.Dispose();
                return null;
            }

            return new GpuKernel(device, shape, null, null, compute, null, null);
        }

        if (device.Backend is D3D12Device d3d12 && path.EndsWith(".hlsl", StringComparison.OrdinalIgnoreCase))
        {
            var compute = new D3D12Compute(d3d12.Handle);

            if (!compute.SetPipelineFromSource(File.ReadAllText(path), function, shape))
            {
                compute.Dispose();
                return null;
            }

            return new GpuKernel(device, shape, compute, null, null, null, null);
        }

        return Load(device, File.ReadAllBytes(path), shape);
    }

    /// <summary>
    /// Submits the dispatches recorded since the last one of these and waits for them, which is what makes their writes
    /// readable.
    /// </summary>
    /// <returns><see langword="true"/> when every backend finished what it was given.</returns>
    /// <remarks>
    /// A dispatch is recorded into the submission its backend is building, and this is what executes it. The layer calls
    /// it when a caller synchronizes, so a frame that records one dispatch per system waits once rather than per dispatch.
    /// </remarks>
    public bool Submit()
    {
        if (m_Disposed)
        {
            throw new ObjectDisposedException(nameof(GpuKernel));
        }

        m_Queued = false;

        if (m_D3D12 is not null)
        {
            return m_D3D12.Submit();
        }

        if (m_Vulkan is not null)
        {
            return m_Vulkan.Submit();
        }

        if (m_Metal is not null)
        {
            return m_Metal.Submit();
        }

        if (m_OpenGL is not null)
        {
            return m_OpenGL.Submit();
        }

        return m_Cuda is null || m_Cuda.Submit();
    }

    /// <summary>
    /// Tells the device this kernel has a dispatch waiting, so that what it recorded is executed in the order the calls
    /// that recorded it were made.
    /// </summary>
    private void Queue()
    {
        if (m_Queued)
        {
            return;
        }

        m_Queued = true;
        m_Device.Computes.Mark(this);
    }

    /// <summary>
    /// Dispatches the kernel over the two blocks a call gives it, which is the shape the pair overloads bind.
    /// </summary>
    /// <param name="source">The block the shader reads.</param>
    /// <param name="destination">The block the shader writes.</param>
    /// <param name="groups">The number of thread groups on the x axis.</param>
    /// <param name="lengths">
    /// The block that holds one element count per buffer, for a kernel that reads <c>Span.Length</c>; <see langword="null"/>
    /// when the kernel does not.
    /// </param>
    /// <param name="parameters">
    /// The block that holds the structure the kernel takes as one value; <see langword="null"/> when the kernel takes none.
    /// </param>
    /// <returns><see langword="true"/> if the dispatch was recorded.</returns>
    public bool TryDispatch(GpuBlock source, GpuBlock destination, uint groups, GpuBlock? lengths = null, GpuBlock? parameters = null)
    {
        if (m_Disposed)
        {
            throw new ObjectDisposedException(nameof(GpuKernel));
        }

        // A kernel of one input and one output is the shape these overloads bind, so another shape is refused here rather
        // than dispatched against slots the shader does not read.
        if (m_Shape.Buffers != 2)
        {
            throw new ArgumentException($"The kernel binds {m_Shape.Buffers} buffers, not 2.", nameof(source));
        }

        Queue();
        return TryDispatchPair(source, destination, groups, lengths, parameters);
    }

    /// <summary>
    /// Runs the kernel over the buffers it declares, in binding order.
    /// </summary>
    /// <param name="buffers">The blocks, in the order the kernel declares them.</param>
    /// <param name="groups">The number of thread groups on the x axis.</param>
    /// <param name="lengths">The block that carries the element counts, or <see langword="null"/> when the kernel takes none.</param>
    /// <param name="parameters">
    /// The block that holds the structure the kernel takes as one value; <see langword="null"/> when the kernel takes none.
    /// </param>
    /// <returns><see langword="true"/> if the dispatch was recorded.</returns>
    /// <exception cref="ArgumentException">Thrown when the number of blocks is not the number the kernel declares.</exception>
    /// <remarks>
    /// Every backend builds its layout from the kernel's shape, so a kernel that declares more than the two buffers this
    /// layer started with is bound with a slot per buffer. CUDA refuses such a kernel earlier than the others only when it
    /// takes a structure as one value: the PTX the translator emits describes the buffers and the block of counts, and
    /// produces no artifact for a program that also binds a structure, which loading reports as a missing artifact rather
    /// than binding the wrong slots.
    /// </remarks>
    public bool TryDispatchMany(ReadOnlySpan<GpuBlock> buffers, uint groups, GpuBlock? lengths = null, GpuBlock? parameters = null)
    {
        if (m_Disposed)
        {
            throw new ObjectDisposedException(nameof(GpuKernel));
        }

        if (buffers.Length == 0)
        {
            throw new ArgumentException("A dispatch runs over at least one block.", nameof(buffers));
        }

        if (buffers.Length != m_Shape.Buffers)
        {
            throw new ArgumentException($"The kernel binds {m_Shape.Buffers} buffers, not {buffers.Length}.", nameof(buffers));
        }

        Queue();

        if (buffers.Length == 2)
        {
            return TryDispatchPair(buffers[0], buffers[1], groups, lengths, parameters);
        }

        // The blocks of one dispatch are a handful of pointers and sizes, so they are walked on the stack, which keeps a
        // frame's worth of dispatches from leaving an array of each behind on the heap.
        var count = buffers.Length;
        var stacked = count <= StackedBuffers;

        if (m_Vulkan is not null && m_Device.Backend is VulkanDevice vulkanBackend)
        {
            var vkProvider = vulkanBackend.Provider;
            Span<nint> vkBuffers = stacked ? stackalloc nint[count] : new nint[count];
            Span<ulong> vkOffsets = stacked ? stackalloc ulong[count] : new ulong[count];
            Span<ulong> vkSizes = stacked ? stackalloc ulong[count] : new ulong[count];

            for (var index = 0; index < count; index++)
            {
                if (buffers[index] is null || !vkProvider.TryGetVulkanBuffer(buffers[index].Storage, out vkBuffers[index], out vkOffsets[index]))
                {
                    return false;
                }

                vkSizes[index] = (ulong) buffers[index].Storage.Length;
            }

            nint vkParameters = 0;
            var vkParametersOffset = 0ul;
            var vkParametersSize = 0ul;

            if (parameters is not null && vkProvider.TryGetVulkanBuffer(parameters.Storage, out vkParameters, out vkParametersOffset))
            {
                vkParametersSize = (ulong) parameters.Storage.Length;
            }

            nint vkLengths = 0;
            var vkLengthsOffset = 0ul;
            var vkLengthsSize = 0ul;

            if (lengths is not null && vkProvider.TryGetVulkanBuffer(lengths.Storage, out vkLengths, out vkLengthsOffset))
            {
                vkLengthsSize = (ulong) lengths.Storage.Length;
            }

            return m_Vulkan.Dispatch(vkBuffers, vkOffsets, vkSizes, vkParameters, vkParametersOffset, vkParametersSize, vkLengths, vkLengthsOffset, vkLengthsSize, groups);
        }

        if (m_OpenGL is not null && m_Device.Backend is GlDevice glBackend)
        {
            var glProvider = glBackend.Provider;
            Span<uint> glBuffers = stacked ? stackalloc uint[count] : new uint[count];
            Span<ulong> glOffsets = stacked ? stackalloc ulong[count] : new ulong[count];
            Span<ulong> glSizes = stacked ? stackalloc ulong[count] : new ulong[count];

            for (var index = 0; index < count; index++)
            {
                if (buffers[index] is null || !glProvider.TryGetBuffer(buffers[index].Storage, out glBuffers[index], out var offset))
                {
                    return false;
                }

                glOffsets[index] = offset;
                glSizes[index] = (ulong) buffers[index].Storage.Length;
            }

            var glParameters = 0u;
            var glParametersOffset = 0ul;
            var glParametersSize = 0ul;

            if (parameters is not null && glProvider.TryGetBuffer(parameters.Storage, out glParameters, out var parametersOffset))
            {
                glParametersOffset = parametersOffset;
                glParametersSize = (ulong) parameters.Storage.Length;
            }

            var glLengths = 0u;
            var glLengthsOffset = 0ul;
            var glLengthsSize = 0ul;

            if (lengths is not null && glProvider.TryGetBuffer(lengths.Storage, out glLengths, out var lengthsOffset))
            {
                glLengthsOffset = lengthsOffset;
                glLengthsSize = (ulong) lengths.Storage.Length;
            }

            return m_OpenGL.Dispatch(glBuffers, glOffsets, glSizes, glParameters, glParametersOffset, glParametersSize, glLengths, glLengthsOffset, glLengthsSize, groups);
        }

        if (m_Metal is not null && m_Device.Backend is MetalDevice metalBackend)
        {
            var metalProvider = metalBackend.Provider;
            Span<nint> metalBuffers = stacked ? stackalloc nint[count] : new nint[count];
            Span<nuint> metalOffsets = stacked ? stackalloc nuint[count] : new nuint[count];

            for (var index = 0; index < count; index++)
            {
                if (buffers[index] is null || !metalProvider.TryGetBuffer(buffers[index].Storage, out metalBuffers[index], out var offset))
                {
                    return false;
                }

                metalOffsets[index] = (nuint) offset;
            }

            nint metalParameters = 0;
            var metalParametersOffset = 0ul;

            if (parameters is not null && metalProvider.TryGetBuffer(parameters.Storage, out metalParameters, out var parametersOffset))
            {
                metalParametersOffset = parametersOffset;
            }

            nint metalLengths = 0;
            var metalLengthsOffset = 0ul;

            if (lengths is not null && metalProvider.TryGetBuffer(lengths.Storage, out metalLengths, out var lengthsOffset))
            {
                metalLengthsOffset = lengthsOffset;
            }

            return m_Metal.Dispatch(metalBuffers, metalOffsets, metalParameters, (nuint) metalParametersOffset, metalLengths, (nuint) metalLengthsOffset, groups, 64);
        }

        if (m_Cuda is not null && m_Device.Backend is CudaDevice cudaBackend)
        {
            var cudaProvider = cudaBackend.Provider;
            Span<ulong> cudaPointers = stacked ? stackalloc ulong[count] : new ulong[count];
            Span<ulong> cudaSizes = stacked ? stackalloc ulong[count] : new ulong[count];

            for (var index = 0; index < count; index++)
            {
                if (buffers[index] is null || !cudaProvider.TryGetPointer(buffers[index].Storage, out cudaPointers[index]))
                {
                    return false;
                }

                cudaSizes[index] = (ulong) buffers[index].Storage.Length;
            }

            var cudaLengths = 0ul;
            var cudaLengthsSize = 0ul;

            if (lengths is not null && cudaProvider.TryGetPointer(lengths.Storage, out var availableLengths))
            {
                cudaLengths = availableLengths;
                cudaLengthsSize = (ulong) lengths.Storage.Length;
            }

            var cudaParameters = 0ul;

            if (parameters is not null && cudaProvider.TryGetPointer(parameters.Storage, out var availableParameters))
            {
                cudaParameters = availableParameters;
            }

            return m_Cuda.Dispatch(cudaPointers, cudaSizes, cudaParameters, cudaLengths, cudaLengthsSize, groups, 64);
        }

        if (m_D3D12 is null || m_Device.Backend is not D3D12Device d3d12)
        {
            return false;
        }

        var provider = d3d12.Provider;
        Span<nint> resources = stacked ? stackalloc nint[count] : new nint[count];
        Span<ulong> addresses = stacked ? stackalloc ulong[count] : new ulong[count];

        for (var index = 0; index < count; index++)
        {
            if (buffers[index] is null || !provider.TryGetResource(buffers[index].Storage, out resources[index], out _))
            {
                return false;
            }

            addresses[index] = D3D12Api.GetVirtualAddress(resources[index]) + (ulong) buffers[index].Storage.Offset;
        }

        var lengthsAddress = 0ul;

        if (lengths is not null && provider.TryGetResource(lengths.Storage, out var lengthsResource, out _))
        {
            lengthsAddress = D3D12Api.GetVirtualAddress(lengthsResource) + (ulong) lengths.Storage.Offset;
        }

        var parametersAddress = 0ul;

        if (parameters is not null && provider.TryGetResource(parameters.Storage, out var parametersResource, out _))
        {
            parametersAddress = D3D12Api.GetVirtualAddress(parametersResource) + (ulong) parameters.Storage.Offset;
        }

        return m_D3D12.DispatchMany(resources, addresses, parametersAddress, lengthsAddress, groups);
    }

    /// <summary>
    /// Runs the kernel over the two blocks a caller with one input and one output has.
    /// </summary>
    /// <param name="source">The block the shader reads.</param>
    /// <param name="destination">The block the shader writes.</param>
    /// <param name="groups">The number of thread groups on the x axis.</param>
    /// <param name="lengths">The block that carries the element counts, or <see langword="null"/> when the kernel takes none.</param>
    /// <param name="parameters">The block of the structure, or <see langword="null"/> when the kernel takes none.</param>
    /// <returns><see langword="true"/> if the dispatch was recorded.</returns>
    private bool TryDispatchPair(GpuBlock source, GpuBlock destination, uint groups, GpuBlock? lengths, GpuBlock? parameters)
    {
        if (source is null || destination is null)
        {
            throw new ArgumentNullException(source is null ? nameof(source) : nameof(destination));
        }

        if (m_Cuda is not null && m_Device.Backend is CudaDevice cuda)
        {
            if (!cuda.Provider.TryGetPointer(source.Storage, out var sourcePointer) ||
                !cuda.Provider.TryGetPointer(destination.Storage, out var destinationPointer))
            {
                return false;
            }

            var lengthsPointer = 0ul;
            var lengthsLength = 0ul;

            if (lengths is not null && cuda.Provider.TryGetPointer(lengths.Storage, out var availableLengths))
            {
                lengthsPointer = availableLengths;
                lengthsLength = (ulong)lengths.Storage.Length;
            }

            var parametersPointer = 0ul;

            if (parameters is not null && cuda.Provider.TryGetPointer(parameters.Storage, out var availableParameters))
            {
                parametersPointer = availableParameters;
            }

            return m_Cuda.Dispatch(sourcePointer, (ulong)source.Storage.Length, destinationPointer, (ulong)destination.Storage.Length, parametersPointer, lengthsPointer, lengthsLength, groups, 64);
        }

        if (m_OpenGL is not null && m_Device.Backend is GlDevice openGL)
        {
            if (!openGL.Provider.TryGetBuffer(source.Storage, out var sourceBuffer, out var sourceOffset) ||
                !openGL.Provider.TryGetBuffer(destination.Storage, out var destinationBuffer, out var destinationOffset))
            {
                return false;
            }

            var lengthsBuffer = 0u;
            var lengthsOffset = 0ul;

            if (lengths is not null && openGL.Provider.TryGetBuffer(lengths.Storage, out var availableLengths, out var availableLengthsOffset))
            {
                lengthsBuffer = availableLengths;
                lengthsOffset = availableLengthsOffset;
            }

            var parametersBuffer = 0u;
            var parametersOffset = 0ul;
            var parametersSize = 0ul;

            if (parameters is not null && openGL.Provider.TryGetBuffer(parameters.Storage, out var availableParameters, out var availableParametersOffset))
            {
                parametersBuffer = availableParameters;
                parametersOffset = availableParametersOffset;
                parametersSize = (ulong)parameters.Storage.Length;
            }

            return m_OpenGL.Dispatch(sourceBuffer, sourceOffset, (ulong)source.Length, destinationBuffer, destinationOffset, (ulong)destination.Length, parametersBuffer, parametersOffset, parametersSize, lengthsBuffer, lengthsOffset, LengthsSize, groups);
        }

        if (m_Metal is not null && m_Device.Backend is MetalDevice metal)
        {
            var metalProvider = metal.Provider;

            if (!metalProvider.TryGetBuffer(source.Storage, out var sourceBuffer, out var sourceOffset) ||
                !metalProvider.TryGetBuffer(destination.Storage, out var destinationBuffer, out var destinationOffset))
            {
                return false;
            }

            nint lengthsBuffer = 0;
            var lengthsOffset = 0ul;

            if (lengths is not null && metalProvider.TryGetBuffer(lengths.Storage, out var availableLengths, out var availableLengthsOffset))
            {
                lengthsBuffer = availableLengths;
                lengthsOffset = availableLengthsOffset;
            }

            nint parametersBuffer = 0;
            var parametersOffset = 0ul;

            if (parameters is not null && metalProvider.TryGetBuffer(parameters.Storage, out var availableParameters, out var availableParametersOffset))
            {
                parametersBuffer = availableParameters;
                parametersOffset = availableParametersOffset;
            }

            return m_Metal.Dispatch(sourceBuffer, (nuint)sourceOffset, destinationBuffer, (nuint)destinationOffset, parametersBuffer, (nuint)parametersOffset, lengthsBuffer, (nuint)lengthsOffset, groups, 64);
        }

        if (m_Vulkan is not null && m_Device.Backend is VulkanDevice vulkan)
        {
            var provider = vulkan.Provider;

            if (!provider.TryGetVulkanBuffer(source.Storage, out var sourceBuffer, out var sourceOffset) ||
                !provider.TryGetVulkanBuffer(destination.Storage, out var destinationBuffer, out var destinationOffset))
            {
                return false;
            }

            nint lengthsBuffer = 0;
            var lengthsOffset = 0ul;

            if (lengths is not null && provider.TryGetVulkanBuffer(lengths.Storage, out var availableLengths, out var availableLengthsOffset))
            {
                lengthsBuffer = availableLengths;
                lengthsOffset = availableLengthsOffset;
            }

            nint parametersBuffer = 0;
            var parametersOffset = 0ul;
            var parametersSize = 0ul;

            if (parameters is not null && provider.TryGetVulkanBuffer(parameters.Storage, out var availableParameters, out var availableParametersOffset))
            {
                parametersBuffer = availableParameters;
                parametersOffset = availableParametersOffset;
                parametersSize = (ulong)parameters.Storage.Length;
            }

            return m_Vulkan.Dispatch(sourceBuffer, sourceOffset, (ulong)source.Length, destinationBuffer, destinationOffset, (ulong)destination.Length, parametersBuffer, parametersOffset, parametersSize, lengthsBuffer, lengthsOffset, LengthsSize, groups);
        }

        if (m_D3D12 is null || m_Device.Backend is not D3D12Device d3d12)
        {
            return false;
        }

        var d3d12Provider = d3d12.Provider;

        if (!d3d12Provider.TryGetResource(source.Storage, out var sourceResource, out _) ||
            !d3d12Provider.TryGetResource(destination.Storage, out var destinationResource, out _))
        {
            return false;
        }

        var sourceAddress = D3D12Api.GetVirtualAddress(sourceResource) + (ulong)source.Storage.Offset;
        var destinationAddress = D3D12Api.GetVirtualAddress(destinationResource) + (ulong)destination.Storage.Offset;

        var lengthsAddress = 0ul;

        if (lengths is not null && d3d12Provider.TryGetResource(lengths.Storage, out var lengthsResource, out _))
        {
            lengthsAddress = D3D12Api.GetVirtualAddress(lengthsResource) + (ulong)lengths.Storage.Offset;
        }

        var parametersAddress = 0ul;

        if (parameters is not null && d3d12Provider.TryGetResource(parameters.Storage, out var parametersResource, out _))
        {
            parametersAddress = D3D12Api.GetVirtualAddress(parametersResource) + (ulong)parameters.Storage.Offset;
        }

        return m_D3D12.Dispatch(sourceResource, sourceAddress, destinationResource, destinationAddress, parametersAddress, lengthsAddress, groups);
    }

    /// <summary>
    /// Releases the pipeline this kernel owns.
    /// </summary>
    public void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        m_Disposed = true;

        // A kernel nobody is going to wait for is dropped from the order, and the backend submits what it recorded and
        // releases itself.
        m_Device.Computes.Forget(this);
        m_D3D12?.Dispose();
        m_Vulkan?.Dispose();
        m_Metal?.Dispose();
        m_OpenGL?.Dispose();
        m_Cuda?.Dispose();
    }
}