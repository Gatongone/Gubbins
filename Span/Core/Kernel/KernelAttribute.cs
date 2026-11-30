namespace Gubbins.Span;

/// <summary>
/// Marks a method as a kernel: the smallest unit of work this library knows how to run over a range of elements.
/// </summary>
/// <remarks>
/// <para>
/// A kernel is ordinary C# that the compiler checks and the central processor runs as written. The attribute adds
/// one thing: the method states the shape of the work, so every execution surface can be projected onto it from
/// that one declaration instead of being written a second time.
/// </para>
/// <para>
/// The shape is the contract:
/// </para>
/// <list type="bullet">
/// <item><description>the method is <see langword="static"/>, returns <see langword="void"/>, and is not generic;</description></item>
/// <item><description>the first parameter is the element index, an <see cref="int"/> named whatever reads best;</description></item>
/// <item><description>each <see cref="ReadOnlySpan{T}"/> after it is a column the kernel reads, and each
/// <see cref="Span{T}"/> is a column it writes;</description></item>
/// <item><description>any remaining parameter is a value the caller supplies once, such as a step.</description></item>
/// </list>
/// <para>
/// The generator emits one projection beside the kernel today: an overload that takes the spans themselves and runs
/// the body over the whole range. It is the same name, so the kernel reads the same whether it is driven one element
/// at a time or over a whole array.
/// </para>
/// <para>
/// The containing type has to be declared <see langword="partial"/>, because that projection is emitted as a member
/// of it.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public static partial class Motion
/// {
///     [Kernel]
///     public static void Integrate(int i, ReadOnlySpan&lt;float&gt; velocity, Span&lt;float&gt; position, float delta)
///     {
///         position[i] += velocity[i] * delta;
///     }
/// }
///
/// // Runs the whole range; the kernel is called once per element with the same index.
/// Motion.Integrate(velocity, position, delta);
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class KernelAttribute : Attribute
{
}
