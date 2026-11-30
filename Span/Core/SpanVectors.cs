using System.Numerics;

namespace Gubbins.Span;

/// <summary>
/// Whether a span operation may run a vector at a time.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Vector.IsHardwareAccelerated"/> is the runtime's own answer, and on its own it is the wrong one: a
/// runtime can report that it accelerates vectors while what it ships is the portable implementation of
/// <see cref="Vector{T}"/>, which runs slower than the scalar loop the operations fall back to. Unity's managed
/// runtimes report acceleration that way, so a build for Unity takes no vector at all.
/// </para>
/// <para>
/// That is a compile option and not a runtime guess, because it is a property of the build target: a Unity build
/// defines <c>UNITY</c>, the same symbol <c>Gubbins.Unsafe</c> reads, and this file follows it. Nothing here is
/// mutable, so the answer is one constant per build beside every operation that reads it.
/// </para>
/// </remarks>
public static class SpanVectors
{
    private static readonly bool s_Accelerated =
#if UNITY
        false;
#else
        Vector.IsHardwareAccelerated;
#endif

    /// <summary>
    /// Whether a span operation may run a vector at a time.
    /// </summary>
    public static bool Accelerated => s_Accelerated;
}
