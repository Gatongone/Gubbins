using System.Runtime.InteropServices;

namespace Gubbins.Graphic;

/// <summary>
/// A kernel loaded on a <see cref="Gpu"/>, with the dispatch a caller makes over typed buffers.
/// </summary>
/// <remarks>
/// <para>
/// The type is what the generated entry point of a <c>[Pass]</c> method dispatches through. It knows the artifact it
/// was loaded from, how many threads a group of it has, and how to turn the buffers of a call into the bindings the
/// backend expects, including the block that carries their element counts. A kernel that reads two buffers and writes one
/// takes the two argument overloads; a kernel that declares more takes <see cref="Run(ReadOnlySpan{GpuBuffer}, GpuBuffer?)"/>, which
/// binds them in the order the kernel declares them.
/// </para>
/// <para>
/// <see cref="Run"/> waits for the dispatch to finish, which is what makes the destination readable when it returns.
/// <see cref="Dispatch"/> records the same work without waiting, for a caller that submits a frame's worth of kernels and
/// synchronizes once.
/// </para>
/// <para>
/// A recorded dispatch runs at the next synchronization point of the layer, not when the call returns, so the order that
/// matters is the one of the calls that make it: a write to a buffer a dispatch reads has to be made before that dispatch
/// is recorded, and a read of what it wrote needs the synchronization point to have passed. Recording a dispatch is a
/// microsecond of work: what a frame pays for a set of them is one submission and one wait.
/// </para>
/// </remarks>
public sealed class Kernel
{
    /// <summary>
    /// The number of element counts the block carries when the kernel declares fewer buffers than that.
    /// </summary>
    private const int MinimumCounts = 4;

    /// <summary>
    /// The number of element counts a dispatch writes where the call is made, rather than on the heap.
    /// </summary>
    private const int StackedCounts = 16;

    /// <summary>
    /// The number of dispatches a kernel records before it has to wait for the ones already in flight.
    /// </summary>
    /// <remarks>
    /// A dispatch reads what the call that recorded it wrote — its element counts, the structure it takes, the block a
    /// span was staged through — when the device runs it, which is after the call returned. One block of each cannot serve
    /// two dispatches in flight together, so a slot of them is taken per dispatch, they are written over in turn, and a
    /// kernel that records more than this many before synchronizing waits once and starts the ring again.
    /// </remarks>
    private const int ScratchInFlight = 64;

    private readonly Gpu m_Gpu;
    private readonly GpuKernel m_Program;

    // One slot per dispatch in flight. Everything a dispatch has to keep until the device reads it lives here, so that a
    // frame records its systems without putting anything on the heap.
    private readonly GpuBlock?[] m_Counts = new GpuBlock?[ScratchInFlight];
    private readonly GpuBlock?[] m_Values = new GpuBlock?[ScratchInFlight];
    private readonly GpuBlock?[] m_Reads = new GpuBlock?[ScratchInFlight];
    private readonly GpuBlock?[] m_Writes = new GpuBlock?[ScratchInFlight];
    private readonly nuint[] m_ValueBytes = new nuint[ScratchInFlight];
    private readonly nuint[] m_ReadBytes = new nuint[ScratchInFlight];
    private readonly nuint[] m_WriteBytes = new nuint[ScratchInFlight];
    private GpuBlock[] m_Blocks = Array.Empty<GpuBlock>();
    private int m_Slot;
    private bool m_Disposed;

    /// <param name="gpu">The layer the kernel runs on.</param>
    /// <param name="name">The kernel name, which is the file name of its artifact.</param>
    /// <param name="program">The pipeline that was loaded for this device.</param>
    /// <param name="threadsPerGroup">The threads in a group the kernel was written for.</param>
    /// <param name="shape">The bindings the kernel declares.</param>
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

        // The block the counts go into is the one piece of a dispatch whose size is known without the caller, so it is
        // taken here, when the kernel is loaded, rather than on the first frame that dispatches it.
        for (var index = 0; index < m_Counts.Length; index++)
        {
            m_Counts[index] = gpu.Memory.Allocate(LengthsSize, GpuAccess.Shared);
        }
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
    /// Gets the size of the block that carries the element counts of the buffers: one unsigned integer per buffer the
    /// kernel declares, and never less than the four the two buffer shape has always carried.
    /// </summary>
    private nuint LengthsSize => (nuint)(Math.Max(MinimumCounts, Shape.Buffers) * sizeof(uint));

    /// <summary>
    /// Takes the slot of the next dispatch, asking the layer to finish the ones in flight when the ring is full.
    /// </summary>
    /// <returns>The slot to write the counts and the values of the dispatch into.</returns>
    private int NextSlot()
    {
        if (m_Slot == ScratchInFlight)
        {
            // Every slot is read by a dispatch that is still in flight, so the layer is asked to finish them before the
            // first of them is written over. Once it returns, nothing recorded is waiting, so the ring starts again.
            m_Gpu.Synchronize();
            m_Slot = 0;
        }

        return m_Slot++;
    }

    /// <summary>
    /// Starts the ring of slots again, which is what a synchronization point makes safe.
    /// </summary>
    /// <remarks>
    /// Every dispatch that was in flight has finished by the time the layer says it has, so the slot a dispatch wrote is
    /// free to be written over even though the kernel itself is not done with the frame.
    /// </remarks>
    internal void ResetSlots() => m_Slot = 0;

    /// <summary>
    /// Takes the block of one slot that holds a value the dispatch reads, growing it when the value is bigger than what
    /// the slot held before.
    /// </summary>
    /// <param name="slot">The slot of the dispatch.</param>
    /// <param name="bytes">The number of bytes the value takes.</param>
    /// <param name="blocks">The blocks of the slot, one array per role.</param>
    /// <param name="sizes">The size of every block of the slot.</param>
    /// <returns>The block, which is written before the dispatch is recorded.</returns>
    private GpuBlock SlotBlock(int slot, nuint bytes, GpuBlock?[] blocks, nuint[] sizes)
    {
        var block = blocks[slot];

        if (block is not null && sizes[slot] >= bytes)
        {
            return block;
        }

        if (block is not null)
        {
            m_Gpu.Memory.Release(block);
        }

        block = m_Gpu.Memory.Allocate(bytes, GpuAccess.Shared);
        blocks[slot] = block;
        sizes[slot] = bytes;

        return block;
    }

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
        var slot = NextSlot();
        var lengths = m_Counts[slot]!;

        // The counts are four numbers of one dispatch, so they are written where the call is made rather than on the
        // heap: a frame records a dispatch per system and the block they go into is the only thing it lends the device.
        Span<uint> counts = stackalloc uint[MinimumCounts];
        counts[0] = (uint) source.Length;
        counts[1] = (uint) target.Length;

        memory.Upload(lengths, MemoryMarshal.AsBytes(counts));

        if (!m_Program.TryDispatch(source.Block, target.Block, groups, lengths, parameters))
        {
            throw new GpuExecutionException($"The kernel '{Name}' did not run.");
        }

        target.MarkWrittenByGpu();
    }

    /// <summary>
    /// Records the kernel over two buffers and a structure it takes as one value, without waiting.
    /// </summary>
    /// <typeparam name="T">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="value">The structure, which is copied into the slot of this dispatch.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    /// <remarks>
    /// This is what a generated entry point calls for a kernel that takes a structure: the value goes into the block the
    /// layer already holds for the dispatch, so a frame that calls it does not allocate the block nor the array a value
    /// would otherwise be stretched into.
    /// </remarks>
    public void Dispatch<T>(GpuBuffer source, GpuBuffer target, in T value) where T : unmanaged
        => Dispatch(source, target, ValueOf(in value), Groups(source));

    /// <summary>
    /// Runs the kernel over two buffers and a structure it takes as one value, and waits for it to finish.
    /// </summary>
    /// <typeparam name="T">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="source">The buffer the kernel reads.</param>
    /// <param name="target">The buffer the kernel writes.</param>
    /// <param name="value">The structure, which is copied into the slot of this dispatch.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Run<T>(GpuBuffer source, GpuBuffer target, in T value) where T : unmanaged
    {
        Dispatch(source, target, in value);
        m_Gpu.Synchronize();
    }

    /// <summary>
    /// Copies a structure into the block of the next dispatch, and answers that block.
    /// </summary>
    /// <typeparam name="T">The type of the structure.</typeparam>
    /// <param name="value">The structure.</param>
    /// <returns>The block the structure was copied into.</returns>
    private GpuBlock ValueOf<T>(in T value) where T : unmanaged => ValueInto(NextSlot(), in value);

    /// <summary>
    /// Copies a structure into the block of one slot, and answers that block.
    /// </summary>
    /// <typeparam name="T">The type of the structure.</typeparam>
    /// <param name="slot">The slot of the dispatch the structure belongs to.</param>
    /// <param name="value">The structure.</param>
    /// <returns>The block the structure was copied into.</returns>
    private unsafe GpuBlock ValueInto<T>(int slot, in T value) where T : unmanaged
    {
        var block = SlotBlock(slot, (nuint)sizeof(T), m_Values, m_ValueBytes);

        Span<T> single = stackalloc T[1];
        single[0] = value;

        m_Gpu.Memory.Upload(block, MemoryMarshal.AsBytes(single));
        return block;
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

        if (sourceCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sourceCount), sourceCount, "The kernel reads a non negative number of elements.");
        }

        if (targetCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(targetCount), targetCount, "The kernel writes a non negative number of elements.");
        }

        var memory = m_Gpu.Memory;
        var lengths = m_Counts[NextSlot()]!;

        Span<uint> counts = stackalloc uint[MinimumCounts];
        counts[0] = (uint) sourceCount;
        counts[1] = (uint) targetCount;

        memory.Upload(lengths, MemoryMarshal.AsBytes(counts));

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
    public void Run(ReadOnlySpan<GpuBuffer> buffers, GpuBuffer? parameters = null)
    {
        Dispatch(buffers, parameters);
        m_Gpu.Synchronize();
    }

    /// <summary>
    /// Runs the kernel over the buffers it declares and a structure it takes as one value, and waits for it to finish.
    /// </summary>
    /// <typeparam name="T">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="buffers">The buffers, in the order the kernel declares them.</param>
    /// <param name="value">The structure, which is copied into the slot of this dispatch.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Run<T>(ReadOnlySpan<GpuBuffer> buffers, in T value) where T : unmanaged
    {
        Dispatch(buffers, in value);
        m_Gpu.Synchronize();
    }

    /// <summary>
    /// Records a dispatch over the buffers a kernel declares and a structure it takes as one value, without waiting.
    /// </summary>
    /// <typeparam name="T">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="buffers">The buffers, in the order the kernel declares them.</param>
    /// <param name="value">The structure, which is copied into the slot of this dispatch.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Dispatch<T>(ReadOnlySpan<GpuBuffer> buffers, in T value) where T : unmanaged
        => Dispatch(buffers, ValueOf(in value));

    /// <summary>
    /// Records a dispatch over the buffers a kernel declares, without waiting.
    /// </summary>
    /// <param name="buffers">The buffers, in the order the kernel declares them.</param>
    /// <param name="parameters">The buffer of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Dispatch(ReadOnlySpan<GpuBuffer> buffers, GpuBuffer? parameters = null)
    {
        Dispatch(buffers, parameters?.Block);
    }

    /// <summary>
    /// Records a dispatch over the buffers a kernel declares and the block of the structure it takes.
    /// </summary>
    /// <param name="buffers">The buffers, in the order the kernel declares them.</param>
    /// <param name="parameters">The block of the structure, or <see langword="null"/> when the kernel takes none.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    /// <remarks>
    /// The blocks and the counts are written into the arrays this kernel keeps, so a frame that dispatches over the same
    /// number of buffers puts nothing on the heap.
    /// </remarks>
    private void Dispatch(ReadOnlySpan<GpuBuffer> buffers, GpuBlock? parameters)
    {
        if (buffers.Length == 0)
        {
            throw new ArgumentException("A dispatch runs over at least one buffer.", nameof(buffers));
        }

        EnsureBlocks(buffers.Length);

        var blocks = m_Blocks.AsSpan(0, buffers.Length);
        Span<int> counts = buffers.Length <= StackedCounts ? stackalloc int[buffers.Length] : new int[buffers.Length];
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

        var groups = (uint) ((length + ThreadsPerGroup - 1) / ThreadsPerGroup);
        Dispatch(blocks, counts, groups, parameters);
    }

    /// <summary>
    /// Grows the blocks of a multi buffer dispatch to hold that many, which happens once per kernel rather than per call.
    /// </summary>
    /// <param name="count">The number of buffers the dispatch binds.</param>
    private void EnsureBlocks(int count)
    {
        if (m_Blocks.Length < count)
        {
            m_Blocks = new GpuBlock[count];
        }
    }

    /// <summary>
    /// Records a dispatch over the blocks a kernel declares, writing one element count per block.
    /// </summary>
    /// <param name="blocks">The blocks, in the order the kernel declares them.</param>
    /// <param name="counts">The element count of every block, in the same order.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    internal void Dispatch(ReadOnlySpan<GpuBlock> blocks, ReadOnlySpan<int> counts, uint groups, GpuBlock? parameters = null)
    {
        if (m_Disposed)
        {
            throw new ObjectDisposedException(nameof(Kernel));
        }

        if (blocks.Length == 0)
        {
            throw new ArgumentException("A dispatch runs over at least one block.", nameof(blocks));
        }

        if (counts.Length != blocks.Length)
        {
            throw new ArgumentException("Every block takes one element count.", nameof(counts));
        }

        if (groups == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(groups), groups, "A dispatch runs at least one group.");
        }

        // The shape is what the layout was built for, so a call that binds another number of blocks is refused here rather
        // than dispatched against slots the shader does not read.
        if (blocks.Length != Shape.Buffers)
        {
            throw new ArgumentException($"The kernel binds {Shape.Buffers} buffers, not {blocks.Length}.", nameof(blocks));
        }

        DispatchCore(blocks, counts, groups, parameters, NextSlot());
    }

    /// <summary>
    /// Records a dispatch over the blocks a kernel declares, with a structure it takes as one value.
    /// </summary>
    /// <typeparam name="T">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="blocks">The blocks, in the order the kernel declares them.</param>
    /// <param name="counts">The element count of every block, in the same order.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <param name="value">The structure, which is copied into the slot of this dispatch beside its counts.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    internal void Dispatch<T>(ReadOnlySpan<GpuBlock> blocks, ReadOnlySpan<int> counts, uint groups, in T value) where T : unmanaged
    {
        Validate(blocks, counts, groups);

        var slot = NextSlot();
        DispatchCore(blocks, counts, groups, ValueInto(slot, in value), slot);
    }

    /// <summary>
    /// Records a dispatch into the slot it is given.
    /// </summary>
    /// <param name="blocks">The blocks, in the order the kernel declares them.</param>
    /// <param name="counts">The element count of every block, in the same order.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    /// <param name="slot">The slot the counts of this dispatch are written into.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    private void DispatchCore(ReadOnlySpan<GpuBlock> blocks, ReadOnlySpan<int> counts, uint groups, GpuBlock? parameters, int slot)
    {
        var memory = m_Gpu.Memory;
        var lengths = m_Counts[slot]!;
        var count = Math.Max(MinimumCounts, blocks.Length);

        // The counts of one dispatch are as many numbers as the kernel binds buffers, which is a handful, so they are
        // written where the call is made unless the kernel declares more than the room the stack has for them.
        Span<uint> values = count <= StackedCounts ? stackalloc uint[count] : new uint[count];
        values.Clear();

        for (var index = 0; index < blocks.Length; index++)
        {
            values[index] = (uint) counts[index];
        }

        memory.Upload(lengths, MemoryMarshal.AsBytes(values));

        if (!m_Program.TryDispatchMany(blocks, groups, lengths, parameters))
        {
            throw new GpuExecutionException($"The kernel '{Name}' did not run.");
        }

        memory.MarkWrittenByGpu(blocks[blocks.Length - 1]);
    }

    /// <summary>
    /// Refuses a dispatch that does not match the kernel, which every shape of the call does the same way.
    /// </summary>
    /// <param name="blocks">The blocks, in the order the kernel declares them.</param>
    /// <param name="counts">The element count of every block, in the same order.</param>
    /// <param name="groups">The number of groups on the x axis.</param>
    private void Validate(ReadOnlySpan<GpuBlock> blocks, ReadOnlySpan<int> counts, uint groups)
    {
        if (m_Disposed)
        {
            throw new ObjectDisposedException(nameof(Kernel));
        }

        if (blocks.Length == 0)
        {
            throw new ArgumentException("A dispatch runs over at least one block.", nameof(blocks));
        }

        if (counts.Length != blocks.Length)
        {
            throw new ArgumentException("Every block takes one element count.", nameof(counts));
        }

        if (groups == 0)
        {
            throw new ArgumentOutOfRangeException(nameof(groups), groups, "A dispatch runs at least one group.");
        }

        // The shape is what the layout was built for, so a call that binds another number of blocks is refused here rather
        // than dispatched against slots the shader does not read.
        if (blocks.Length != Shape.Buffers)
        {
            throw new ArgumentException($"The kernel binds {Shape.Buffers} buffers, not {blocks.Length}.", nameof(blocks));
        }
    }

    /// <summary>
    /// Runs the kernel over two spans, staging them through blocks of this kernel, and waits for it to finish.
    /// </summary>
    /// <typeparam name="T">The element type, which is an unmanaged value.</typeparam>
    /// <param name="source">The values the kernel reads.</param>
    /// <param name="target">The span the kernel writes.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    /// <remarks>
    /// The blocks the values are staged through belong to the kernel and are taken once, so a frame that stages its data
    /// through the layer copies it instead of allocating a buffer for it.
    /// </remarks>
    public void Run<T>(ReadOnlySpan<T> source, Span<T> target) where T : unmanaged
        => Stage(source, target, null);

    /// <summary>
    /// Runs the kernel over two spans and a structure it takes as one value, and waits for it to finish.
    /// </summary>
    /// <typeparam name="T">The element type, which is an unmanaged value.</typeparam>
    /// <typeparam name="TValue">The type of the structure, which is the one the kernel declares.</typeparam>
    /// <param name="source">The values the kernel reads.</param>
    /// <param name="target">The span the kernel writes.</param>
    /// <param name="value">The structure, which is copied into the slot of this dispatch.</param>
    /// <exception cref="GpuExecutionException">Thrown when the dispatch did not run.</exception>
    public void Run<T, TValue>(ReadOnlySpan<T> source, Span<T> target, in TValue value)
        where T : unmanaged
        where TValue : unmanaged
        => Stage(source, target, ValueOf(in value));

    /// <summary>
    /// Stages two spans through the blocks of one dispatch, runs the kernel over them, and copies the result back.
    /// </summary>
    /// <typeparam name="T">The element type, which is an unmanaged value.</typeparam>
    /// <param name="source">The values the kernel reads.</param>
    /// <param name="target">The span the kernel writes.</param>
    /// <param name="parameters">The block of the structure the kernel takes, or <see langword="null"/> when it takes none.</param>
    private unsafe void Stage<T>(ReadOnlySpan<T> source, Span<T> target, GpuBlock? parameters) where T : unmanaged
    {
        var count = Math.Min(source.Length, target.Length);

        if (count is 0)
        {
            return;
        }

        var bytes = (nuint)((long)count * sizeof(T));
        var memory = m_Gpu.Memory;
        var slot = NextSlot();

        var input = SlotBlock(slot, bytes, m_Reads, m_ReadBytes);
        var output = SlotBlock(slot, bytes, m_Writes, m_WriteBytes);

        memory.Upload(input, MemoryMarshal.AsBytes(source.Slice(0, count)));

        var lengths = m_Counts[slot]!;
        Span<uint> counts = stackalloc uint[MinimumCounts];
        counts[0] = (uint)count;
        counts[1] = (uint)target.Length;
        memory.Upload(lengths, MemoryMarshal.AsBytes(counts));

        if (!m_Program.TryDispatch(input, output, (uint)((count + ThreadsPerGroup - 1) / ThreadsPerGroup), lengths, parameters))
        {
            throw new GpuExecutionException($"The kernel '{Name}' did not run.");
        }

        memory.MarkWrittenByGpu(output);
        m_Gpu.Synchronize();

        MemoryMarshal.Cast<byte, T>(output.CpuView()).Slice(0, count).CopyTo(target);
    }


    /// <summary>
    /// Releases the pipeline and every block a dispatch of this kernel was lent.
    /// </summary>
    internal void Dispose()
    {
        if (m_Disposed)
        {
            return;
        }

        m_Disposed = true;

        Release(m_Counts);
        Release(m_Values);
        Release(m_Reads);
        Release(m_Writes);

        m_Program.Dispose();
    }

    /// <summary>
    /// Releases one set of slot blocks and forgets them.
    /// </summary>
    /// <param name="blocks">The blocks of the slots.</param>
    private void Release(GpuBlock?[] blocks)
    {
        for (var index = 0; index < blocks.Length; index++)
        {
            if (blocks[index] is not null)
            {
                m_Gpu.Memory.Release(blocks[index]!);
                blocks[index] = null;
            }
        }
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