using System;
using System.Numerics;

namespace Gubbins.Span;

/// <summary>
/// Whether a span operation may run a vector at a time.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Vector.IsHardwareAccelerated"/> is the runtime's own answer, and it is not enough on its own: a runtime
/// can report that it accelerates vectors while what it actually ships is the portable implementation of
/// <see cref="Vector{T}"/>, which runs slower than the scalar loop the operations fall back to. Unity's managed
/// runtimes report acceleration that way, so a game on Unity ran slower with the vector path than without it.
/// </para>
/// <para>
/// The answer lives here rather than in each operation, so a game has one switch: <see cref="Enable"/> takes the
/// vector path wherever the runtime reports acceleration, for a target measured to be faster with it, and
/// <see cref="Disable"/> keeps every operation on the scalar loop. The default is the vector path on a runtime that
/// has it, and the scalar loop on a runtime that only says it has it.
/// </para>
/// </remarks>
public static class SpanVectors
{
    /// <summary>
    /// Whether the runtime itself reports that it accelerates vectors.
    /// </summary>
    private static readonly bool s_Hardware = Vector.IsHardwareAccelerated;

    private static bool s_Accelerated = s_Hardware && !IsEmulated();

    /// <summary>
    /// Whether the runtime reports that it accelerates vectors, whatever this library then decides to use.
    /// </summary>
    public static bool Hardware => s_Hardware;

    /// <summary>
    /// Whether a span operation may run a vector at a time.
    /// </summary>
    public static bool Accelerated => s_Accelerated;

    /// <summary>
    /// Takes the vector path wherever the runtime reports acceleration, for a target measured to be faster with it.
    /// </summary>
    public static void Enable() => s_Accelerated = s_Hardware;

    /// <summary>
    /// Keeps every span operation on the scalar loop.
    /// </summary>
    public static void Disable() => s_Accelerated = false;

    /// <summary>
    /// Whether the runtime reports acceleration that its vector implementation does not have.
    /// </summary>
    /// <remarks>
    /// Unity is what this is for: its managed runtimes ship the portable implementation of <see cref="Vector{T}"/>
    /// while reporting that vectors are accelerated. It is asked by assembly name because a runtime that may or may
    /// not be there is the only thing this assembly can ask about without referencing it.
    /// </remarks>
    /// <returns><see langword="true"/> when the vector path should be refused on this runtime.</returns>
    private static bool IsEmulated()
    {
        if (!s_Hardware)
        {
            return false;
        }

        try
        {
            return Type.GetType("UnityEngine.Application, UnityEngine.CoreModule") is not null ||
                   Type.GetType("UnityEngine.Application, UnityEngine") is not null;
        }
        catch (Exception)
        {
            // A type lookup that fails to resolve is a runtime without the type, not a reason to fail the caller.
            return false;
        }
    }
}
