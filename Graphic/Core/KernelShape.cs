namespace Gubbins.Graphic;

/// <summary>
/// The bindings a kernel declares: how many data buffers it takes, and whether it also takes a structure as one value.
/// </summary>
/// <remarks>
/// <para>
/// The translator numbers the bindings in the order the kernel declares them: the data buffers first, then the
/// structure when there is one, then the block that carries the element counts. A backend builds its layout from this,
/// so the runtime binds the same slots the shader reads.
/// </para>
/// <para>
/// A shape is written by naming what the kernel is, not by filling a pair of values in the order the fields happen to
/// have: <c>KernelShape.WithBuffers(3)</c> reads as what it is, where <c>KernelShape.WithBuffers(3)</c> does not.
/// </para>
/// <para>
/// A kernel with no data buffer is not a kernel: it would have nothing to read or write.
/// </para>
/// </remarks>
public readonly struct KernelShape
{
    /// <summary>
    /// The number of data buffers the kernel takes.
    /// </summary>
    private readonly int m_Buffers;

    /// <param name="buffers">The number of data buffers, which is at least one.</param>
    /// <param name="hasParameters">Whether the kernel also takes a structure as one value.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when no buffer is declared.</exception>
    private KernelShape(int buffers, bool hasParameters)
    {
        if (buffers < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(buffers), buffers, "A kernel takes at least one data buffer.");
        }

        m_Buffers = buffers;
        HasParameters = hasParameters;
    }

    /// <summary>
    /// Gets the shape of a kernel that binds <paramref name="buffers"/> buffers and no structure.
    /// </summary>
    /// <param name="buffers">The number of data buffers, which is at least one.</param>
    /// <returns>The shape.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when no buffer is declared.</exception>
    public static KernelShape WithBuffers(int buffers) => new(buffers, false);

    /// <summary>
    /// Gets the shape of a kernel that binds <paramref name="buffers"/> buffers and a structure as one value.
    /// </summary>
    /// <param name="buffers">The number of data buffers, which is at least one.</param>
    /// <returns>The shape.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when no buffer is declared.</exception>
    public static KernelShape WithBuffersAndValue(int buffers) => new(buffers, true);

    /// <summary>
    /// Gets the number of data buffers the kernel takes.
    /// </summary>
    public int Buffers => m_Buffers == 0 ? 2 : m_Buffers;

    /// <summary>
    /// Gets whether the kernel also takes a structure as one value.
    /// </summary>
    public bool HasParameters { get; }

    /// <summary>
    /// Gets the number of bindings the layout has: the buffers, the structure when there is one, and the counts.
    /// </summary>
    public int Bindings => Buffers + (HasParameters ? 2 : 1);

    /// <summary>
    /// Gets the binding of the block that carries the structure, or <c>-1</c> when the kernel takes none.
    /// </summary>
    public int ParametersBinding => HasParameters ? Buffers : -1;

    /// <summary>
    /// Gets the binding of the block that carries the element counts.
    /// </summary>
    public int LengthsBinding => HasParameters ? Buffers + 1 : Buffers;

    /// <summary>
    /// The shape a kernel that reads one buffer and writes another, and takes no structure, declares.
    /// </summary>
    public static readonly KernelShape OneReadOneWrite = WithBuffers(2);
}
