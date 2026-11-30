namespace Gubbins.Span.Tests;

/// <summary>
/// Kernels declared the way a consumer declares them: ordinary C# in a partial type, marked with
/// <see cref="PassAttribute"/>.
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
    [Pass]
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
    [Pass]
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
    [Pass]
    public static void Add(int i, ReadOnlySpan<float> left, ReadOnlySpan<float> right, Span<float> result)
    {
        result[i] = left[i] + right[i];
    }

    /// <summary>
    /// Writes a column from the square root of another, which is a body the projection can run a vector at a time.
    /// </summary>
    /// <param name="i">The element index.</param>
    /// <param name="source">The column read.</param>
    /// <param name="result">The column written.</param>
    [Pass]
    public static void Root(int i, ReadOnlySpan<float> source, Span<float> result)
    {
        result[i] = MathF.Sqrt(source[i]) * 2f;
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
/// Exercises the span projection the kernel generator emits beside a <c>[Pass]</c> method.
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

    /// <summary>
    /// Over a range long enough to fill whole vectors and leave a remainder, the projection computes exactly what
    /// the kernel computes one element at a time.
    /// </summary>
    [Test]
    public void Projection_ShouldMatchTheKernelOverALongRange()
    {
        const int Length = 1003;

        var velocity = new float[Length];
        var position = new float[Length];
        var expected = new float[Length];

        for (var index = 0; index < Length; index++)
        {
            velocity[index] = index * 0.25f;
            position[index] = index * 0.5f;
            expected[index] = position[index] + velocity[index] * 3f;
        }

        KernelTestKernels.Integrate(velocity, position, 3f);

        Assert.That(position, Is.EqualTo(expected));
    }

    /// <summary>
    /// A body the projection can vectorize, over a range with a remainder, still lands on the scalar result.
    /// </summary>
    [Test]
    public void Projection_ShouldMatchTheVectorAndScalarPaths()
    {
        const int Length = 1001;

        var source = new float[Length];
        var result = new float[Length];
        var expected = new float[Length];

        for (var index = 0; index < Length; index++)
        {
            source[index] = index;
            expected[index] = MathF.Sqrt(source[index]) * 2f;
        }

        KernelTestKernels.Root(source, result);

        Assert.That(result, Is.EqualTo(expected));
    }

    /// <summary>
    /// The overload that spreads a long range over the workers computes the same columns as the one that stays on
    /// the calling thread, and a short range stays on the calling thread.
    /// </summary>
    [Test]
    public void Projection_ShouldAgreeAcrossTheSpanAndArrayOverloads()
    {
        const int Length = 300_000;
        const int Short = 128;

        var left = new float[Length];
        var right = new float[Length];
        var throughArray = new float[Length];
        var throughSpan = new float[Length];

        for (var index = 0; index < Length; index++)
        {
            left[index] = index;
            right[index] = index * 0.5f;
        }

        KernelTestKernels.Add(left, right, throughArray);
        KernelTestKernels.Add(left.AsSpan(), right.AsSpan(), throughSpan.AsSpan());

        Assert.That(throughArray, Is.EqualTo(throughSpan));
        Assert.That(throughArray[Length - 1], Is.EqualTo(left[Length - 1] + right[Length - 1]));

        var shortLeft = left[..Short];
        var shortRight = right[..Short];
        var shortResult = new float[Short];

        KernelTestKernels.Add(shortLeft, shortRight, shortResult);

        Assert.That(shortResult[Short - 1], Is.EqualTo(shortLeft[Short - 1] + shortRight[Short - 1]));
    }
}
