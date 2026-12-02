using Gubbins.Entities;

namespace Gubbins.Graphic.Tests;

/// <summary>
/// Covers what a frame is allowed to leave on the heap, which is nothing.
/// </summary>
/// <remarks>
/// The entry points a frame calls are the generated ones: a dispatch over buffers, a dispatch over spans, a kernel that
/// takes a structure, and a pass of the entity projection over the chunks of a query. Each of them has to record its work
/// into what the layer already holds, so the bytes a call allocates are measured after the first call has taken them, and
/// a regression shows up as a test that fails rather than as a garbage collection in a frame.
/// </remarks>
public sealed class AllocationTests
{
    private const int Iterations = 64;

    private const int Warmup = 256;

    private static readonly ComponentFilter EveryColumn = new ComponentFilter()
        .Include<ProbeVelocity, ProbeAcceleration, ProbePosition>();

    /// <summary>
    /// A dispatch over buffers, over spans, and over a structure allocates nothing once the layer has taken the blocks it
    /// works through.
    /// </summary>
    [Test]
    public void DispatchAndStaging_DoNotAllocateAPerFrameCall()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        if (!Directory.Exists(Gpu.KernelDirectory) || Directory.GetFiles(Gpu.KernelDirectory).Length == 0)
        {
            Assert.Ignore("The kernel artifacts were not built beside this test.");
            return;
        }

        using (gpu)
        {
            var pair = gpu.LoadKernel(KernelAuthoringTests.Motion.IntegrateArtifact, 64, KernelShape.WithBuffers(2));
            var buckets = gpu.LoadKernel(ManyProbeKernels.SumArtifact, 64, KernelShape.WithBuffers(3));

            using var first = gpu.Upload(Fill(1024));
            using var second = gpu.Upload(Fill(1024));
            using var third = gpu.Allocate<int>(1024);

            var three = new[] { first, second, third };
            var values = new Position[64];
            var results = new Position[64];

            AssertZero("a recorded dispatch", () => pair.Dispatch(first, second));
            gpu.Synchronize();

            AssertZero("a dispatch over the buffers a kernel declares", () => buckets.Dispatch(three));
            gpu.Synchronize();

            AssertZero("a kernel that takes a structure", () => KernelAuthoringTests.Motion.Shift(gpu, values, results, new Gain(2f, 1f)));
            AssertZero("a kernel of three buffers that takes a structure", () => ManyProbeKernels.Weighted(gpu, first, second, third, new Weight { Value = 3 }));
            AssertZero("a kernel staged through spans", () => KernelAuthoringTests.Motion.Integrate(gpu, values.AsSpan(), results.AsSpan()));
            AssertZero("the synchronization point", () => gpu.Synchronize());
        }
    }

    /// <summary>
    /// One pass of the entity projection records every chunk it matches without allocating for any of them.
    /// </summary>
    [Test]
    public void EntityProjection_DoesNotAllocatePerChunk()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        if (!Directory.Exists(Gpu.KernelDirectory) || Directory.GetFiles(Gpu.KernelDirectory).Length == 0)
        {
            Assert.Ignore("The kernel artifacts were not built beside this test.");
            return;
        }

        using (gpu)
        {
            using var repository = new EntityRepository(gpu.Memory.Allocator.GetAllocator(), chunkSizeBytes: 256);

            // Enough entities that the query matches several chunks, which is the case a per chunk allocation would show up
            // in.
            for (var index = 0; index < 1024; index++)
            {
                repository.Insert(new ProbeVelocity(2), new ProbeAcceleration(3), new ProbePosition(10));
            }

            var chunks = repository.Command(EveryColumn).Deferred();

            Assert.That(chunks.SegmentCount, Is.GreaterThan(1), "the query matches more than one chunk");

            AssertZero("a pass of the entity projection", () => EntityProbeKernels.Advance(gpu, repository));
            AssertZero("a pass over columns of another shape", () => EntityManyKernels.Advance(gpu, repository));

            // The projection that walks the entities on the central processor keeps the filter it queries with beside the
            // kernel too, so it costs nothing either.
            AssertZero("a pass over the entities on the central processor", () => EntityProbeKernels.Advance(repository));
            AssertZero("a pass over columns of another shape on the central processor", () => EntityManyKernels.Advance(repository));

            // A pass whose kernel takes a value is given it for every dispatch of the pass, and the value is copied into the
            // slot of the dispatch rather than staged through a buffer.
            AssertZero("a pass that takes a value", () => EntityManyKernels.Gain(gpu, repository, new ProbeGain(3)));
        }
    }

    /// <summary>
    /// Warms an action up and then asserts that repeating it leaves the heap where it was.
    /// </summary>
    /// <param name="label">What is being called.</param>
    /// <param name="action">The call a frame makes.</param>
    private static void AssertZero(string label, Action action)
    {
        // The first calls of a kernel take what it works through - the blocks of its dispatches, the filter of its query,
        // the pass it records into - so the meter is started once the layer has taken them and the frames after that are
        // the ones it measures.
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

    private static int[] Fill(int count)
    {
        var values = new int[count];

        for (var index = 0; index < count; index++)
        {
            values[index] = index % 5 + 1;
        }

        return values;
    }
}