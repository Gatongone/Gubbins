using System.Numerics;

namespace Gubbins.Span.Tests;

/// <summary>
/// Covers what the span operations a frame calls leave on the heap, which is nothing.
/// </summary>
/// <remarks>
/// A system walks its columns every frame, so an operation that allocates would push the garbage collector into the
/// frame budget on its own. The lookups and the calls are measured after their first use, which is what a frame sees.
/// </remarks>
public sealed class AllocationTests
{
    private const int Length = 4096;

    private const int Iterations = 256;

    private const int Warmup = 16;

    /// <summary>
    /// Resolving an operation and calling it over a span allocates nothing, for numbers, real math and vectors.
    /// </summary>
    [Test]
    public void SpanOperations_DoNotAllocateAPerCall()
    {
        var left = new int[Length];
        var right = new int[Length];
        var result = new int[Length];
        var mask = new bool[Length];

        for (var index = 0; index < Length; index++)
        {
            left[index] = index;
            right[index] = 2;
        }

        var numbers = SpanOperations.GetOperation<int, ISpanNumberOperation<int>>();
        var shifts = SpanOperations.GetOperation<int, ISpanShift<int>>();
        var equals = SpanOperations.GetOperation<int, ISpanEquals<int>>();
        var reals = SpanOperations.GetOperation<float, ISpanRealOperation<float>>();
        var vectors = SpanOperations.GetOperation<Vector3, ISpanVectorOperation<Vector3>>();

        Assert.That(numbers, Is.Not.Null, "a number operation is registered for an int");
        Assert.That(shifts, Is.Not.Null, "a shift operation is registered for an int");
        Assert.That(equals, Is.Not.Null, "a comparison is registered for an int");
        Assert.That(reals, Is.Not.Null, "a real operation is registered for a float");
        Assert.That(vectors, Is.Not.Null, "a vector operation is registered for a Vector3");

        var floats = new float[Length];
        var floatResults = new float[Length];

        for (var index = 0; index < Length; index++)
        {
            floats[index] = index * 0.5f;
        }

        var a = new Vector3[Length];
        var b = new Vector3[Length];
        var c = new Vector3[Length];
        var dots = new Vector3[Length];
        var lengths = new float[Length];

        AssertZero("resolving an operation", () => SpanOperations.GetOperation<int, ISpanNumberOperation<int>>());
        AssertZero("a number operation", () => numbers!.Add(left, 2, result));
        AssertZero("a masked number operation", () => numbers!.AddMasked(left, 2, result, mask));
        AssertZero("a number operation over its own result", () => numbers!.Add(result, 1, result));
        AssertZero("a shift", () => shifts!.ShiftLeft(left, 2, result));
        AssertZero("a masked shift", () => shifts!.ShiftLeftMasked(left, 2, result, mask));
        AssertZero("a comparison", () => equals!.Equals(left, right, mask));
        AssertZero("a square root", () => reals!.Sqrt(floats, floatResults));
        AssertZero("a clamp", () => reals!.Clamp(floats, 0f, 1f, floatResults));
        AssertZero("a sine", () => reals!.Sin(floats, floatResults));
        AssertZero("a dot product", () => vectors!.Dot(a, b, dots));
        AssertZero("a cross product", () => vectors!.Cross(a, b, c));
        AssertZero("a normalization", () => vectors!.Normalize(a, c));
        AssertZero("a length", () => vectors!.Length(a, lengths));
    }

    /// <summary>
    /// Splitting a range across the workers allocates nothing once the workers are there.
    /// </summary>
    [Test]
    public void ParallelRange_DoesNotAllocateAPerCall()
    {
        var values = new int[Length];

        AssertZero("splitting a range", () => ParallelRange.For(Length, values, static (start, length, state) => { }));
        AssertZero("splitting a range across a worker count", () => ParallelRange.For(Length, 2, values, static (start, length, state) => { }));
    }

    /// <summary>
    /// The projection the kernel generator emits allocates nothing, whether the caller hands it spans or arrays.
    /// </summary>
    [Test]
    public void KernelProjections_DoNotAllocateAPerCall()
    {
        var left = new float[Length];
        var right = new float[Length];
        var result = new float[Length];

        for (var index = 0; index < Length; index++)
        {
            left[index] = index;
            right[index] = index * 0.5f;
        }

        AssertZero("a projection over spans", () => KernelTestKernels.Add(left.AsSpan(), right.AsSpan(), result.AsSpan()));
        AssertZero("a projection over arrays", () => KernelTestKernels.Add(left, right, result));
    }

    /// <summary>
    /// Warms an action up and then asserts that repeating it leaves the heap where it was.
    /// </summary>
    /// <param name="label">What is being called.</param>
    /// <param name="action">The call a frame makes.</param>
    private static void AssertZero(string label, Action action)
    {
        for (var index = 0; index < Warmup; index++)
        {
            action();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var index = 0; index < Iterations; index++)
        {
            action();
        }

        var after = GC.GetAllocatedBytesForCurrentThread();
        var perCall = (after - before) / (double)Iterations;

        Assert.That(perCall, Is.Zero, $"{label} allocated {perCall} bytes a call");
    }
}
