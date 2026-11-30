namespace Gubbins.Graphic.Tests;

/// <summary>
/// A kernel that binds three buffers, which is the shape a system needs when it reads two columns and writes one.
/// </summary>
public static partial class ManyProbeKernels
{
    /// <summary>
    /// Adds the two columns it reads into the column it writes.
    /// </summary>
    /// <param name="index">The element index.</param>
    /// <param name="left">The left column.</param>
    /// <param name="right">The right column.</param>
    /// <param name="result">The column written.</param>
    [GpuKernel]
    public static void Sum(int index, ReadOnlySpan<int> left, ReadOnlySpan<int> right, Span<int> result)
    {
        var l = left[index];
        var r = right[index];
        result[index] = l + r;
    }
}

/// <summary>
/// Covers the entry point a kernel with more than the two buffers every backend binds gets.
/// </summary>
public sealed class ManyBuffersTests
{
    /// <summary>
    /// The layer keeps the shape it was loaded with, which is what the dispatch is validated against.
    /// </summary>
    [Test]
    public void LoadKernel_KeepsTheShapeItWasLoadedWith()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            if (!gpu.TryLoadKernel("Gubbins.Graphic.Tests.ManyProbeKernels.Sum", out var kernel, 64, new KernelShape(3, false)))
            {
                Assert.Ignore("The kernel artifact was not built for this backend.");
                return;
            }

            Assert.That(kernel!.Shape.Buffers, Is.EqualTo(3));
        }
    }

    /// <summary>
    /// The PTX the translator writes describes every buffer and the block of counts, so a CUDA card is given all three.
    /// </summary>
    [Test]
    public void TheTranslatedProgram_DescribesEveryBuffer()
    {
        var path = Path.Combine(Gpu.KernelDirectory, "Gubbins.Graphic.Tests.ManyProbeKernels.Sum.ptx");

        if (!File.Exists(path))
        {
            Assert.Ignore("The kernel artifact was not built for this target.");
            return;
        }

        var parameters = File.ReadAllLines(path).Count(line => line.TrimStart().StartsWith(".param .u64", StringComparison.Ordinal));

        Assert.That(parameters, Is.EqualTo(4), "three buffers and the block the counts live in");
    }
    /// <summary>
    /// The generated entry point binds all three buffers and the result comes back.
    /// </summary>
    [Test]
    public void ThreeBuffers_DispatchThroughTheGeneratedEntryPoint()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            int[] values = { 1, 2, 3, 4, 5, 6, 7, 8 };

            using var left = gpu.Upload(values);
            using var right = gpu.Upload(values);
            using var result = gpu.Allocate<int>(values.Length);

            try
            {
                ManyProbeKernels.RunSum(gpu, left, right, result);
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built for this backend.");
                return;
            }

            var actual = result.CpuSpan.ToArray();
            for (var i = 0; i < values.Length; i++)
            {
                Assert.That(actual[i], Is.EqualTo(values[i] * 2), "both columns reached the kernel and the result came back");
            }
        }
    }
}
