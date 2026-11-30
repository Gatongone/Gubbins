namespace Gubbins.Span.Tests;

/// <summary>
/// Covers the switch the vector path is taken with, which is not the same question as whether the runtime says it
/// accelerates vectors.
/// </summary>
/// <remarks>
/// The tests run on a runtime that does accelerate vectors, so a case that needs the switch to be off turns it off
/// and turns it back on again, and a case that needs hardware acceleration is skipped where the runtime lacks it.
/// </remarks>
[TestFixture]
public sealed class SpanVectorsTests
{
    /// <summary>
    /// Turning the vector path off leaves the lookups a supported operation to answer with, and it computes the
    /// column.
    /// </summary>
    [Test]
    public void Disable_ShouldFallBackToTheScalarOperation()
    {
        var left = new float[64];
        var result = new float[64];

        for (var index = 0; index < left.Length; index++)
        {
            left[index] = index + 1f;
        }

        var accelerated = SpanOperations.GetOperation<float, ISpanNumberOperation<float>>();
        Assert.That(accelerated, Is.Not.Null, "a number operation is registered for a float");

        try
        {
            SpanVectors.Disable();
            Assert.That(SpanVectors.Accelerated, Is.False, "the vector path is off");

            var scalar = SpanOperations.GetOperation<float, ISpanNumberOperation<float>>();
            Assert.That(scalar, Is.Not.Null, "the scalar operation answers when the vector path is off");

            if (SpanVectors.Hardware)
            {
                Assert.That(ReferenceEquals(accelerated, scalar), Is.False, "the lookup stops choosing the vector operation");
            }

            scalar!.Add(left, 2f, result);

            for (var index = 0; index < result.Length; index++)
            {
                Assert.That(result[index], Is.EqualTo(left[index] + 2f));
            }
        }
        finally
        {
            SpanVectors.Enable();
        }

        Assert.That(SpanVectors.Accelerated, Is.EqualTo(SpanVectors.Hardware), "the switch is back where it started");
    }

    /// <summary>
    /// A projection generated for a kernel reads the same switch: with the vector path off it still computes what the
    /// kernel defines, over a range with a remainder.
    /// </summary>
    [Test]
    public void GeneratedProjection_ShouldRespectTheSwitch()
    {
        const int Length = 1_001;

        var source = new float[Length];
        var result = new float[Length];
        var expected = new float[Length];

        for (var index = 0; index < Length; index++)
        {
            source[index] = index;
            expected[index] = MathF.Sqrt(source[index]) * 2f;
        }

        try
        {
            SpanVectors.Disable();
            KernelTestKernels.Root(source, result);
        }
        finally
        {
            SpanVectors.Enable();
        }

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// The switch cannot claim acceleration the runtime does not have.
    /// </summary>
    [Test]
    public void Enable_ShouldNotClaimAccelerationTheRuntimeLacks()
    {
        try
        {
            SpanVectors.Enable();
            Assert.That(SpanVectors.Accelerated, Is.EqualTo(SpanVectors.Hardware));
        }
        finally
        {
            SpanVectors.Enable();
        }
    }
}
