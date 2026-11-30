namespace Gubbins.Span.Tests;

/// <summary>
/// Kernels declared the way a consumer declares them: ordinary C# in a partial type, marked with
/// <see cref="KernelAttribute"/>.
/// </summary>
public static partial class KernelTestKernels
{
    /// <summary>
    /// Reads one column and writes another, with a value the caller supplies once.
    /// </summary>
    /// <param name="i">The element index.</param>
    /// <param name="velocity">The column read.</param>
    /// <param name="position">The column written.</param>
    /// <param name="delta">The scale applied to every element.</param>
    [Kernel]
    public static void Integrate(int i, ReadOnlySpan<float> velocity, Span<float> position, float delta)
    {
        position[i] += velocity[i] * delta;
    }

    /// <summary>
    /// Reads a value by <see langword="in"/> reference, which is how a step structure crosses over.
    /// </summary>
    /// <param name="index">The element index.</param>
    /// <param name="value">The column written in place.</param>
    /// <param name="step">The value every element is computed with.</param>
    [Kernel]
    public static void Scale(int index, Span<float> value, in ScaleStep step)
    {
        value[index] *= step.Factor;
    }

    /// <summary>
    /// Writes a column from two others, which is the shape a pair operation takes.
    /// </summary>
    /// <param name="i">The element index.</param>
    /// <param name="left">The left column.</param>
    /// <param name="right">The right column.</param>
    /// <param name="result">The column written.</param>
    [Kernel]
    public static void Add(int i, ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> result)
    {
        result[i] = left[i] + right[i];
    }
}

/// <summary>
/// The value one <see cref="KernelTestKernels.Scale"/> call applies to every element.
/// </summary>
public struct ScaleStep
{
    /// <summary>
    /// The factor every element is multiplied by.
    /// </summary>
    public float Factor;
}

/// <summary>
/// Exercises the span projection the kernel generator emits beside a <c>[Kernel]</c> method.
/// </summary>
[TestFixture]
public class KernelSpanProjectionTests
{
    /// <summary>
    /// The projection walks the whole range and calls the kernel once per element.
    /// </summary>
    [Test]
    public void Projection_ShouldRunTheKernelOverTheWholeRange()
    {
        var velocity = new float[] { 1f, 2f, 3f, 4f };
        var position = new float[] { 10f, 20f, 30f, 40f };

        KernelTestKernels.Integrate(velocity, position, 2f);

        Assert.That(position, Is.EqualTo(new[] { 12f, 24f, 36f, 48f }));
    }

    /// <summary>
    /// A value passed by <see langword="in"/> reference reaches every element, and the column is written in place.
    /// </summary>
    [Test]
    public void Projection_ShouldPassTheValueToEveryElement()
    {
        var value = new float[] { 1f, 2f, 3f };

        KernelTestKernels.Scale(value, new ScaleStep { Factor = 2.5f });

        Assert.That(value, Is.EqualTo(new[] { 2.5f, 5f, 7.5f }));
    }

    /// <summary>
    /// Two read columns and one written column run over the range.
    /// </summary>
    [Test]
    public void Projection_ShouldRunOverEveryColumn()
    {
        var left = new float[] { 1f, 2f, 3f };
        var right = new float[] { 10f, 20f, 30f };
        var result = new float[3];

        KernelTestKernels.Add(left, right, result);

        Assert.That(result, Is.EqualTo(new[] { 11f, 22f, 33f }));
    }

    /// <summary>
    /// Spans of different lengths are walked up to the shortest one, so a kernel never indexes past a column.
    /// </summary>
    [Test]
    public void Projection_ShouldWalkUpToTheShortestSpan()
    {
        var velocity = new float[] { 1f, 2f, 3f };
        var position = new float[] { 10f, 20f };

        KernelTestKernels.Integrate(velocity, position, 1f);

        Assert.That(position, Is.EqualTo(new[] { 11f, 22f }));
    }

    /// <summary>
    /// The kernel is still ordinary C# a caller may run one element at a time.
    /// </summary>
    [Test]
    public void Kernel_ShouldStillBeCallablePerElement()
    {
        var velocity = new float[] { 1f, 2f };
        var position = new float[] { 0f, 0f };

        KernelTestKernels.Integrate(0, velocity, position, 5f);
        KernelTestKernels.Integrate(1, velocity, position, 5f);

        Assert.That(position, Is.EqualTo(new[] { 5f, 10f }));
    }
}
