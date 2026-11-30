namespace Gubbins.Span;

/// <summary>
/// Selects one scalar number operation from an <see cref="ISpanNumberOperation{T}"/> implementation.
/// </summary>
public enum NumberOperation
{
    /// <summary>
    /// Adds the operand to every element.
    /// </summary>
    Add,

    /// <summary>
    /// Subtracts the operand from every element.
    /// </summary>
    Subtract,

    /// <summary>
    /// Multiplies every element by the operand.
    /// </summary>
    Multiply,

    /// <summary>
    /// Divides every element by the operand.
    /// </summary>
    Divide,

    /// <summary>
    /// Replaces every element with its remainder modulo the operand.
    /// </summary>
    Modulo
}

/// <summary>
/// Declares span operations for a component whose storage <b>is</b> the bridged value: the component contains exactly
/// one instance field of the operation's value type, and that field is all the operation touches.
/// </summary>
/// <remarks>
/// <c>Span&lt;Component&gt;</c> is reinterpreted as <c>Span&lt;V&gt;</c> with <c>MemoryMarshal.Cast</c>, so one component
/// maps to exactly one <c>V</c>. The generator requires "single instance field, and it is the bridged member" because
/// that is the only shape whose layout it can prove. Use <see cref="SpanToAttribute"/> when the component has no such
/// member but its overall layout is equivalent to one <c>V</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = true)]
public sealed class SpanAsAttribute : Attribute
{
    /// <summary>
    /// Initializes the attribute with the operation interfaces to generate.
    /// </summary>
    /// <param name="operations">Operation interface types that should be generated for the annotated struct.</param>
    public SpanAsAttribute(params Type[] operations) { }

    /// <summary>
    /// Backward-compatible overload for existing call sites that bind generation metadata explicitly.
    /// </summary>
    /// <param name="type">Legacy operation type argument retained for compatibility.</param>
    /// <param name="member">The component member to bind generated operations to.</param>
    /// <param name="method">A custom generated extension method name.</param>
    /// <param name="overwrite">A method name that should be overwritten/replaced by generation.</param>
    public SpanAsAttribute(Type type, string member, string method, string overwrite)
    {
        Member = member;
        Method = method;
        Overwrite = overwrite;
    }

    /// <summary>
    /// Optional component member name that listed operations should bind to.
    /// </summary>
    public string Member { get; set; } = string.Empty;

    /// <summary>
    /// Optional custom generated extension method name.
    /// </summary>
    public string Method { get; set; } = string.Empty;

    /// <summary>
    /// Optional generated method name to overwrite.
    /// </summary>
    public string Overwrite { get; set; } = string.Empty;
}

/// <summary>
/// Declares span operations for a component whose <b>layout</b> is equivalent to the operation's value type: the
/// component has no such member, but its fields taken together are one <c>V</c> (four <c>float</c> fields forming a
/// <c>Vector4</c>, for example).
/// </summary>
/// <remarks>
/// <para>
/// <c>Span&lt;Component&gt;</c> is still reinterpreted as <c>Span&lt;V&gt;</c> with <c>MemoryMarshal.Cast</c>, so one
/// component maps to exactly one <c>V</c>; the difference from <see cref="SpanAsAttribute"/> is that the operation covers
/// <b>every</b> field of the component instead of a single member.
/// </para>
/// <para>
/// The generator verifies the layout rather than a member: every instance field must have a known size, the sequential
/// layout (with natural alignment) must have no padding, and the total size must equal the value type's size. Explicit
/// layouts, packed layouts and fixed-size buffers are rejected.
/// </para>
/// <para>
/// This is a layout assertion, not a member contract, so keep field order aligned with the target type's semantics:
/// <c>struct Orientation { float X, Y, Z, W; }</c> maps to <c>Vector4(X, Y, Z, W)</c>.
/// </para>
/// </remarks>
[AttributeUsage(AttributeTargets.Struct, AllowMultiple = true)]
public sealed class SpanToAttribute : Attribute
{
    /// <summary>
    /// Initializes the attribute with the operation interfaces to generate.
    /// </summary>
    /// <param name="operations">Operation interface types that should be generated for the annotated struct.</param>
    public SpanToAttribute(params Type[] operations) { }

    /// <summary>
    /// Partial field-to-lane mapping, one <c>"Field:Lane"</c> entry per listed field, in any order.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Lists the fields whose lane assignment is worth stating. Unlisted fields keep the positional mapping (the n-th
    /// instance field feeds the n-th lane), which is what the zero-copy reinterpret always does.
    /// </para>
    /// <para>
    /// The mapping is a checked assertion, not a rearrangement: because the bridge reinterprets the component's memory,
    /// a listed field's lane must be its own physical position, otherwise the declaration is rejected (GUB3010) instead
    /// of silently producing wrong results.
    /// </para>
    /// <para>
    /// Attribute arguments do not accept tuples, so pairs are encoded as strings; <c>"Y:X"</c> and <c>"Y=X"</c> are both
    /// accepted, and the lane may be a name (<c>"X"</c>) or a zero-based index (<c>"0"</c>).
    /// </para>
    /// <para>
    /// <c>[SpanTo(typeof(ISpanVectorOperation&lt;Vector2&gt;), Lane = new[] { "Z:Y" })]</c> on
    /// <c>struct RotationXZ { public float X; public float Z; }</c> states that <c>Z</c> is the <c>Y</c> lane (and
    /// <c>X</c> is <c>X</c> by position).
    /// </para>
    /// </remarks>
    public string[] Lane { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Optional custom generated extension method name.
    /// </summary>
    public string Method { get; set; } = string.Empty;

    /// <summary>
    /// Optional generated method name to overwrite, paired with <see cref="Method"/>.
    /// </summary>
    public string Overwrite { get; set; } = string.Empty;
}
/// <summary>
/// Registers and resolves span operation implementations for component types.

/// </summary>
/// <summary>
/// Registers and resolves span operation implementations for component types.
/// </summary>
/// <remarks>
/// <para>
/// One type has one implementation: the fastest one its hardware can run. Registration order is the preference
/// order, and lookup returns the first entry that reports <see cref="ISpanOperation{T}.Supported"/>, so an
/// accelerated implementation is registered ahead of the scalar one that answers everywhere. That is the whole of
/// the fallback story: there is no requested capability to miss and no silent downgrade, because the caller never
/// asks for a mode in the first place.
/// </para>
/// <para>
/// Parallelism is not part of this at all. An operation walks the range it is given on the calling thread; a caller
/// that owns a whole range and wants it split does that with <see cref="ParallelRange"/> and calls the operation on
/// each slice. That keeps the two concerns from nesting each other's worker pools.
/// </para>
/// </remarks>
public static class SpanOperations
{
    /// <summary>
    /// Internal storage for the registered implementations of one component type, in preference order.
    /// </summary>
    private static class Registered<T>
    {
        internal static readonly List<ISpanOperation<T>> Operations = new();
    }

    static SpanOperations()
    {
        // Accelerated implementations first, so lookup finds them where the hardware runs them.
        RegisterSpanOperation(new SimdNumberOperation<int>());
        RegisterSpanOperation(new SimdNumberOperation<uint>());
        RegisterSpanOperation(new SimdNumberOperation<long>());
        RegisterSpanOperation(new SimdNumberOperation<ulong>());
        RegisterSpanOperation(new SimdNumberOperation<float>());
        RegisterSpanOperation(new SimdNumberOperation<double>());
#if NET7_0_OR_GREATER
        RegisterSpanOperation(new SimdIntOperation());
        RegisterSpanOperation(new SimdUintOperation());
        RegisterSpanOperation(new SimdLongOperation());
        RegisterSpanOperation(new SimdUlongOperation());
#endif
        RegisterSpanOperation(new SimdFloatOperation());
        RegisterSpanOperation(new SimdDoubleOperation());
        RegisterSpanOperation(new SimdVector2Operation());
        RegisterSpanOperation(new SimdVector3Operation());
        RegisterSpanOperation(new SimdVector4Operation());

        // Scalar implementations next: the answer for every type on every machine.
        RegisterSpanOperation(new SerialNumberOperation<int>());
        RegisterSpanOperation(new SerialNumberOperation<uint>());
        RegisterSpanOperation(new SerialNumberOperation<long>());
        RegisterSpanOperation(new SerialNumberOperation<ulong>());
        RegisterSpanOperation(new SerialNumberOperation<float>());
        RegisterSpanOperation(new SerialNumberOperation<double>());
        RegisterSpanOperation(new SerialIntOperation());
        RegisterSpanOperation(new SerialUintOperation());
        RegisterSpanOperation(new SerialLongOperation());
        RegisterSpanOperation(new SerialUlongOperation());
        RegisterSpanOperation(new SerialFloatOperation());
        RegisterSpanOperation(new SerialDoubleOperation());
        RegisterSpanOperation(new SerialVector2Operation());
        RegisterSpanOperation(new SerialVector3Operation());
        RegisterSpanOperation(new SerialVector4Operation());
    }

    /// <summary>
    /// Registers a span operation implementation for a component type.
    /// </summary>
    /// <typeparam name="T">The component type the operation applies to.</typeparam>
    /// <param name="operation">The operation implementation to register.</param>
    /// <param name="front">
    /// Registers ahead of the already registered implementations, so a platform specific backend can take priority
    /// while the built-in implementation stays available as a fallback.
    /// </param>
    public static void RegisterSpanOperation<T>(ISpanOperation<T> operation, bool front = false)
    {
        if (front)
        {
            Registered<T>.Operations.Insert(0, operation);
        }
        else
        {
            Registered<T>.Operations.Add(operation);
        }
    }

    /// <summary>
    /// Gets the first supported implementation of <typeparamref name="TOperation"/> for <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The component type the operation applies to.</typeparam>
    /// <typeparam name="TOperation">The specific operation interface or class to resolve.</typeparam>
    /// <returns>
    /// The first supported implementation of type <typeparamref name="TOperation"/>, or <see langword="null"/>
    /// when the type has no implementation of that shape.
    /// </returns>
    /// <remarks>
    /// Candidates are inspected without being removed from their registration list. The component's type
    /// initializer is forced first, because that is where a generated adapter registers itself.
    /// </remarks>
    public static TOperation? GetOperation<T, TOperation>() where TOperation : class, ISpanOperation<T>
    {
        // A struct's static constructor only runs on first static access, and naming T as a type argument does not
        // count as one: without this the generated adapter would be missing on the very first lookup.
        _ = ComponentRegistration<T>.Initialized;

        foreach (var operation in Registered<T>.Operations)
        {
            if (operation is TOperation { Supported: true } result)
            {
                return result;
            }
        }

        return null;
    }

    /// <summary>
    /// Runs the type initializer of <typeparamref name="T"/> exactly once, on first read.
    /// </summary>
    /// <typeparam name="T">The component type whose adapter should be registered.</typeparam>
    private static class ComponentRegistration<T>
    {
        /// <summary>Reading this field is what forces <typeparamref name="T"/>'s static constructor to run.</summary>
        public static readonly bool Initialized = Initialize();

        private static bool Initialize()
        {
            System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(T).TypeHandle);
            return true;
        }
    }
}
