namespace Gubbins.Span;

/// <summary>
/// Marks a method as a kernel: the smallest unit of work this library knows how to run over a range of elements.
/// </summary>
/// <remarks>
/// <para>
/// A kernel is ordinary C# that the compiler checks and the central processor runs as written. The attribute adds one
/// thing: the method states the shape of the work, so every execution surface is projected onto it from that one
/// declaration instead of being written a second time.
/// </para>
/// <para>
/// The shape is the contract:
/// </para>
/// <list type="bullet">
/// <item><description>the method is <see langword="static"/>, returns <see langword="void"/>, and is not generic;</description></item>
/// <item><description>the first parameter is the element index, an <see cref="int"/> named whatever reads best;</description></item>
/// <item><description>each <see cref="ReadOnlySpan{T}"/> after it is a column the kernel reads, and the <see cref="Span{T}"/>
/// last is the column it writes;</description></item>
/// <item><description>any remaining parameter is a value the caller supplies once, such as a step.</description></item>
/// </list>
/// <para>
/// The projections are overloads of the kernel, so the call reads the same whichever surface it runs on:
/// </para>
/// <list type="bullet">
/// <item><description><c>Integrate(velocity, position, delta)</c> runs the body over the ranges themselves;</description></item>
/// <item><description><c>Integrate(repository, delta)</c> runs it once per entity the columns of its signature are stored
/// on, which is the projection the entities package emits;</description></item>
/// <item><description><c>Integrate(gpu, source, target)</c> dispatches it on the device, which is the projection the
/// graphic package emits when the body fits the subset.</description></item>
/// </list>
/// <para>
/// The containing type has to be declared <see langword="partial"/>, because a projection is emitted as a member of it.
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
