
namespace Gubbins.Graphic.D3D12;

/// <summary>
/// Runs one compute pipeline on a D3D12 device: a root signature with one root descriptor per binding the kernel declares,
/// a pipeline state loaded from the HLSL the system compiles, and a compute queue the bridge does not own.
/// </summary>
/// <remarks>
/// The root descriptors are the shape this layer binds: one per buffer the kernel declares, then one for the block that
/// carries the structure a kernel takes when there is one, and one for the block that carries the lengths. All of them are
/// unordered access views because the shader declares
/// them that way, so that one translation of a kernel can bind the same way on a backend that has a single address space
/// for resources. Resources are created in the common state and copied from the common state, so every dispatch starts and
/// ends by putting them back there.
/// </remarks>
internal sealed unsafe class D3D12Compute : IDisposable
{
    private readonly nint m_Device;
    private readonly nint m_Queue;
    private readonly nint m_Allocator;
    private readonly nint m_List;
    private readonly nint m_Fence;
    private nint m_RootSignature;
    private nint m_Pipeline;
    private ulong m_FenceValue;
    private KernelShape m_Shape = KernelShape.OneReadOneWrite;
    private readonly List<nint> m_Touched = new();
    private bool m_Pending;
    private bool m_Disposed;

    /// <param name="device">The <c>ID3D12Device</c> to run on.</param>
    /// <exception cref="D3D12Exception">Thrown when the queue, the allocator, the list or the fence cannot be created.</exception>
    internal D3D12Compute(nint device)
    {
        m_Device = device;

        var queueDescription = new D3D12CommandQueueDesc { Type = D3D12Api.COMMAND_LIST_TYPE_COMPUTE, NodeMask = 1 };
        if (D3D12Api.CreateCommandQueue(device, &queueDescription, out m_Queue) < 0 || m_Queue == 0)
        {
            throw new D3D12Exception("CreateCommandQueue failed for the compute queue.");
        }

        if (D3D12Api.CreateCommandAllocator(device, D3D12Api.COMMAND_LIST_TYPE_COMPUTE, out m_Allocator) < 0 || m_Allocator == 0)
        {
            throw new D3D12Exception("CreateCommandAllocator failed for the compute allocator.");
        }

        if (D3D12Api.CreateCommandList(device, m_Allocator, D3D12Api.COMMAND_LIST_TYPE_COMPUTE, out m_List) < 0 || m_List == 0)
        {
            throw new D3D12Exception("CreateCommandList failed for the compute list.");
        }

        // CreateCommandList hands back a recording list, and an allocator cannot be reset while a list recorded into it is
        // still open, so the initial session is closed here.
        if (D3D12Api.CloseCommandList(m_List) < 0)
        {
            throw new D3D12Exception("Closing the initial compute list failed.");
        }

        if (D3D12Api.CreateFence(device, out m_Fence) < 0 || m_Fence == 0)
        {
            throw new D3D12Exception("CreateFence failed for the compute fence.");
        }
    }

    /// <summary>
    /// Loads a pipeline state from bytecode, replacing the one that is already loaded.
    /// </summary>
    /// <param name="bytecode">The compiled shader.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
    /// <returns><see langword="true"/> if the pipeline state was created.</returns>
    internal bool SetPipeline(scoped ReadOnlySpan<byte> bytecode, KernelShape shape)
    {
        if (m_Disposed || bytecode.Length == 0)
        {
            return false;
        }

        // The layout is built from the shape, so it is set before the signature is, and a pipeline that declares a
        // different number of bindings needs a new one.
        if (m_RootSignature != 0 && m_Shape.Bindings != shape.Bindings)
        {
            D3D12Api.Release(m_RootSignature);
            m_RootSignature = 0;
        }

        m_Shape = shape;

        if (m_Pipeline != 0)
        {
            D3D12Api.Release(m_Pipeline);
            m_Pipeline = 0;
        }

        if (m_RootSignature == 0 && !CreateRootSignature())
        {
            return false;
        }

        fixed (byte* code = bytecode)
        {
            var description = new D3D12ComputePipelineStateDesc
            {
                RootSignature = m_RootSignature,
                Shader = new D3D12ShaderBytecode { Data = code, Size = (nuint)bytecode.Length },
                NodeMask = 1,
                Flags = D3D12Api.PIPELINE_STATE_FLAG_NONE
            };

            var hr = D3D12Api.CreateComputePipelineState(m_Device, &description, out m_Pipeline);
            if (hr < 0 || m_Pipeline == 0)
            {
                m_Pipeline = 0;
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Loads a pipeline state from the HLSL a kernel was translated to, which the system compiles here.
    /// </summary>
    /// <param name="source">The HLSL of the kernel.</param>
    /// <param name="function">The function to compile.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
    /// <returns><see langword="true"/> if the pipeline state was created.</returns>
    /// <exception cref="D3D12Exception">Thrown when the system has no compiler or it refuses the program.</exception>
    internal bool SetPipelineFromSource(string source, string function, KernelShape shape)
    {
        if (m_Disposed || string.IsNullOrEmpty(source))
        {
            return false;
        }

        return SetPipeline(D3D12Api.CompileShader(source, function), shape);
    }

    /// <summary>
    /// Runs the loaded pipeline over two buffers, which is the shape a caller with one input and one output has.
    /// </summary>
    /// <param name="sourceResource">The <c>ID3D12Resource</c> the input lives in, for the transition barriers.</param>
    /// <param name="sourceAddress">The GPU address of the input, bound as an unordered access view.</param>
    /// <param name="destinationResource">The <c>ID3D12Resource</c> the output lives in.</param>
    /// <param name="destinationAddress">The GPU address of the output, bound as an unordered access view.</param>
    /// <param name="parametersAddress">The GPU address of the structure, or <see langword="0"/> when the kernel takes none.</param>
    /// <param name="lengthsAddress">The GPU address of the counts, or <see langword="0"/> when the kernel takes none.</param>
    /// <param name="groups">The number of thread groups to dispatch on the x axis.</param>
    /// <returns><see langword="true"/> if the dispatch was recorded.</returns>
    internal bool Dispatch(nint sourceResource, ulong sourceAddress, nint destinationResource, ulong destinationAddress, ulong parametersAddress, ulong lengthsAddress, uint groups)
        => DispatchMany(
            stackalloc nint[] { sourceResource, destinationResource },
            stackalloc ulong[] { sourceAddress, destinationAddress },
            parametersAddress,
            lengthsAddress,
            groups);

    /// <summary>
    /// Runs the loaded pipeline over the buffers of one dispatch.
    /// </summary>
    /// <param name="resources">The <c>ID3D12Resource</c> of every buffer, in binding order, for the transition barriers.</param>
    /// <param name="addresses">The GPU address of every buffer, in binding order.</param>
    /// <param name="parametersAddress">The GPU address of the structure, or <see langword="0"/> when the kernel takes none.</param>
    /// <param name="lengthsAddress">The GPU address of the counts, or <see langword="0"/> when the kernel takes none.</param>
    /// <param name="groups">The number of thread groups to dispatch on the x axis.</param>
    /// <returns><see langword="true"/> if the dispatch was recorded.</returns>
    /// <remarks>
    /// The dispatch is recorded into the command list the submission is being built in, which is closed and executed by
    /// <see cref="Submit"/>. A resource enters the unordered access state the first time it is bound in a submission and
    /// leaves it when the submission is executed, so a pass over many chunks pays one transition per resource rather than
    /// two per dispatch.
    /// </remarks>
    internal bool DispatchMany(ReadOnlySpan<nint> resources, ReadOnlySpan<ulong> addresses, ulong parametersAddress, ulong lengthsAddress, uint groups)
    {
        if (m_Disposed || m_Pipeline == 0 || groups == 0 || resources.Length != addresses.Length || resources.Length != m_Shape.Buffers)
        {
            return false;
        }

        for (var index = 0; index < resources.Length; index++)
        {
            if (resources[index] == 0)
            {
                return false;
            }
        }

        if (!m_Pending)
        {
            if (D3D12Api.ResetCommandAllocator(m_Allocator) < 0 || D3D12Api.ResetCommandList(m_List, m_Allocator) < 0)
            {
                return false;
            }

            D3D12Api.SetComputeRootSignature(m_List, m_RootSignature);
            D3D12Api.SetPipelineState(m_List, m_Pipeline);
            m_Touched.Clear();
            m_Pending = true;
        }

        for (var index = 0; index < resources.Length; index++)
        {
            // A buffer bound twice is one resource, so it is transitioned once and both bindings read the same memory.
            if (Touch(resources[index]))
            {
                Transition(resources[index], D3D12Api.RESOURCE_STATE_COMMON, D3D12Api.RESOURCE_STATE_UNORDERED_ACCESS);
            }

            D3D12Api.SetComputeRootUnorderedAccessView(m_List, (uint)index, addresses[index]);
        }

        if (parametersAddress != 0)
        {
            D3D12Api.SetComputeRootUnorderedAccessView(m_List, (uint)m_Shape.ParametersBinding, parametersAddress);
        }

        if (lengthsAddress != 0)
        {
            D3D12Api.SetComputeRootUnorderedAccessView(m_List, (uint)m_Shape.LengthsBinding, lengthsAddress);
        }

        D3D12Api.Dispatch(m_List, groups, 1, 1);
        return true;
    }

    /// <summary>
    /// Executes the dispatches recorded since the last one of these and waits for them, which is what makes their writes
    /// readable.
    /// </summary>
    /// <returns><see langword="true"/> if the submission ran to completion.</returns>
    /// <remarks>
    /// Every resource the submission touched goes back to the common state, which is where the bridge's copies expect to
    /// find it, so the resources are left as they were found however many dispatches read them.
    /// </remarks>
    internal bool Submit()
    {
        if (m_Disposed || !m_Pending)
        {
            return true;
        }

        m_Pending = false;

        for (var index = 0; index < m_Touched.Count; index++)
        {
            Transition(m_Touched[index], D3D12Api.RESOURCE_STATE_UNORDERED_ACCESS, D3D12Api.RESOURCE_STATE_COMMON);
        }

        m_Touched.Clear();

        if (D3D12Api.CloseCommandList(m_List) < 0)
        {
            return false;
        }

        D3D12Api.ExecuteCommandLists(m_Queue, m_List);

        m_FenceValue++;
        return D3D12Api.Signal(m_Queue, m_Fence, m_FenceValue) >= 0 && D3D12Api.WaitForFence(m_Fence, m_FenceValue);
    }

    /// <summary>
    /// Records that a resource is used by the submission, answering whether it is the first time.
    /// </summary>
    /// <param name="resource">The resource.</param>
    /// <returns><see langword="true"/> when the resource was not used by this submission before.</returns>
    private bool Touch(nint resource)
    {
        for (var index = 0; index < m_Touched.Count; index++)
        {
            if (m_Touched[index] == resource)
            {
                return false;
            }
        }

        m_Touched.Add(resource);
        return true;
    }

    /// <summary>
    /// Records one state transition on the list.
    /// </summary>
    /// <param name="resource">The resource.</param>
    /// <param name="before">The state it leaves.</param>
    /// <param name="after">The state it enters.</param>
    private void Transition(nint resource, int before, int after)
    {
        var barrier = new D3D12ResourceBarrier
        {
            Type = D3D12Api.RESOURCE_BARRIER_TYPE_TRANSITION,
            Subresource = unchecked((uint)D3D12Api.RESOURCE_BARRIER_ALL_SUBRESOURCES),
            StateBefore = before,
            StateAfter = after
        };

        barrier.Resource = resource;
        D3D12Api.ResourceBarrier(m_List, &barrier);
    }

    /// <summary>
    /// Builds the root signature the pipeline state needs.
    /// </summary>
    /// <returns><see langword="true"/> if the signature was created.</returns>
    private bool CreateRootSignature()
    {
        // A root descriptor on its own reports no size, which is why the block that carries the lengths is bound beside
        // the buffers rather than read from one of them.
        var bindings = m_Shape.Bindings;
        var parameters = stackalloc D3D12RootParameter[bindings];

        for (var index = 0; index < bindings; index++)
        {
            parameters[index] = new D3D12RootParameter
            {
                Type = D3D12Api.ROOT_PARAMETER_TYPE_UAV,
                ShaderRegister = (uint)index,
                RegisterSpace = 0,
                ShaderVisibility = D3D12Api.SHADER_VISIBILITY_ALL
            };
        }

        var description = new D3D12RootSignatureDesc
        {
            ParameterCount = (uint)bindings,
            Parameters = parameters,
            Flags = D3D12Api.ROOT_SIGNATURE_FLAGS_NONE
        };

        var serialize = D3D12Api.SerializeRootSignature(&description, out var blob, out var error);
        if (serialize < 0 || blob == 0)
        {
            if (error != 0)
            {
                D3D12Api.Release(error);
            }

            return false;
        }

        var result = D3D12Api.CreateRootSignature(m_Device, D3D12Api.BlobData(blob), D3D12Api.BlobSize(blob), out m_RootSignature);
        D3D12Api.Release(blob);

        if (error != 0)
        {
            D3D12Api.Release(error);
        }

        return result >= 0 && m_RootSignature != 0;
    }

    /// <summary>
    /// Releases the fence, the queue, the allocator, the list, the pipeline and the root signature.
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
            D3D12Api.Release(m_Pipeline);
        }

        if (m_RootSignature != 0)
        {
            D3D12Api.Release(m_RootSignature);
        }

        D3D12Api.Release(m_Fence);
        D3D12Api.Release(m_List);
        D3D12Api.Release(m_Allocator);
        D3D12Api.Release(m_Queue);
    }
}