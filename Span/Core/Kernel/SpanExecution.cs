namespace Gubbins.Span;

/// <summary>
/// Describes how a span kernel walks the elements: one at a time, or a vector at a time.
/// </summary>
/// <remarks>
/// <para>
/// The two values are the halves of the old <c>Serial</c> and <c>Simd</c> registrations. They are not two
/// implementations: the loop is one loop, and the value only picks the step width. Collapsing them is what makes the
/// kernel the only thing worth registering.
/// </para>
/// <para>
/// The type is internal on purpose. A caller asks for an operation, not for a lane width; the width is derived from
/// the kernel and the hardware. The value survives as the seam the migration passes through, and as what a parity
/// test or a benchmark sets when it needs to pin one lowering.
/// </para>
/// </remarks>
internal readonly struct SpanExecution
{
    /// <summary>
    /// Gets whether the loop steps a vector at a time. Ignored when the hardware has no acceleration.
    /// </summary>
    public readonly bool UseVector;

    private SpanExecution(bool useVector)
    {
        UseVector = useVector;
    }

    /// <summary>
    /// One element at a time.
    /// </summary>
    public static readonly SpanExecution Serial = new(false);

    /// <summary>
    /// A vector at a time.
    /// </summary>
    public static readonly SpanExecution Simd = new(true);
}
