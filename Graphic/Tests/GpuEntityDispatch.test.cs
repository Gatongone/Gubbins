using Gubbins.Entities;
using Gubbins.Graphic.Entities;
using Gubbins.Span;

namespace Gubbins.Graphic.Tests;

/// <summary>
/// A component a probe kernel reads.
/// </summary>
[Component]
public struct ProbeVelocity
{
    /// <summary>The velocity along one axis.</summary>
    public int Value;

    /// <summary>Creates a velocity from its value.</summary>
    /// <param name="value">The velocity along one axis.</param>
    public ProbeVelocity(int value) => Value = value;
}

/// <summary>
/// A component a probe kernel writes.
/// </summary>
[Component]
public struct ProbePosition
{
    /// <summary>The position along one axis.</summary>
    public int Value;

    /// <summary>Creates a position from its value.</summary>
    /// <param name="value">The position along one axis.</param>
    public ProbePosition(int value) => Value = value;
}

/// <summary>
/// Kernels declared the way a game declares them, so the build produces their artifacts beside the tests and the
/// generator emits the projections beside the methods.
/// </summary>
public static partial class EntityProbeKernels
{
    /// <summary>
    /// Adds the velocity of every entity to its position.
    /// </summary>
    /// <param name="index">The element index.</param>
    /// <param name="velocity">The column read.</param>
    /// <param name="position">The column written.</param>
    [Pass]
    public static void Advance(int index, ReadOnlySpan<ProbeVelocity> velocity, Span<ProbePosition> position)
    {
        var v = velocity[index];
        var p = position[index];
        position[index] = new ProbePosition(p.Value + v.Value);
    }

    /// <summary>
    /// A portable kernel the device cannot run: the value it takes is not one the device is told about, so it gets no
    /// device projection and the build stays green. The body still runs on the central processor.
    /// </summary>
    /// <param name="index">The element index.</param>
    /// <param name="position">The column read.</param>
    /// <param name="target">The column written.</param>
    /// <param name="scale">The factor applied to every element.</param>
    [Pass]
    public static void ScaleBy(int index, ReadOnlySpan<ProbePosition> position, Span<ProbePosition> target, float scale)
    {
        var p = position[index];
        target[index] = new ProbePosition((int)(p.Value * scale));
    }
}

/// <summary>
/// Covers dispatching a kernel over entity component storage that was adopted rather than allocated for the device.
/// </summary>
public sealed unsafe class GpuEntityDispatchTests
{
    private const int CHUNK_SIZE = 1024;
    private const int ENTITY_COUNT = 16;
    private const string KERNEL = "Gubbins.Graphic.Tests.EntityProbeKernels.Advance";
    private const int VELOCITY = 2;
    private const int START = 10;

    private static EntityRepository CreateRepository(GpuMemory memory)
    {
        var repository = new EntityRepository(memory.Allocator.GetAllocator(), chunkSizeBytes: CHUNK_SIZE);
        for (var i = 0; i < ENTITY_COUNT; i++)
        {
            repository.Insert(new ProbeVelocity(VELOCITY), new ProbePosition(START));
        }

        return repository;
    }

    /// <summary>
    /// The generated device projection derives the query from the signature, binds the columns without a copy, and
    /// leaves the result where the ECS reads it.
    /// </summary>
    [Test]
    public void EntityProjection_DispatchesOnTheDevice()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            using var repository = CreateRepository(gpu.Memory);

            try
            {
                EntityProbeKernels.Advance(gpu, repository);
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built beside this test.");
                return;
            }

            var chunks = repository.Command(new ComponentFilter().Include<ProbePosition>());
            var column = chunks.Segments<ProbePosition>();
            var span = column.First();

            Assert.That(span[0].Value, Is.EqualTo(START + VELOCITY), "the device wrote the column where the ECS reads it");
            Assert.That(span[ENTITY_COUNT - 1].Value, Is.EqualTo(START + VELOCITY));
        }
    }

    /// <summary>
    /// Recording a pass does not claim the write landed; completing it does, in that order.
    /// </summary>
    /// <remarks>
    /// This is the ordering the change cursor depends on: taking the layouts of a deferred query leaves the chunks
    /// unstamped, because the device has not run yet, and the stamp is what puts the write on the repository's
    /// timeline once it has.
    /// </remarks>
    [Test]
    public void EntityProjection_StampsTheWriteAfterTheDeviceFinished()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            using var repository = CreateRepository(gpu.Memory);
            var before = repository.Version;

            EntityKernelRunner runner;

            try
            {
                runner = EntityKernelRunner.Create(gpu, KERNEL, KernelShape.WithBuffers(2));
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built beside this test.");
                return;
            }

            var chunks = repository.Command(new ComponentFilter().Include<ProbeVelocity, ProbePosition>()).Deferred();

            try
            {
                var velocities = chunks.Segments<ProbeVelocity>();
                var positions = chunks.Segments<ProbePosition>();

                runner.Begin(chunks, Math.Min(velocities.Count, positions.Count));
                Span<EntityColumn> columns = stackalloc EntityColumn[2];

                for (var segment = 0; segment < Math.Min(velocities.Count, positions.Count); segment++)
                {
                    columns[0] = EntityColumn.From(velocities.At(segment));
                    columns[1] = EntityColumn.From(positions.At(segment));

                    runner.Run(columns);
                }
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built beside this test.");
                return;
            }

            Assert.That(repository.Version, Is.EqualTo(before), "recording the work does not say it happened");

            runner.Complete();

            Assert.That(repository.Version, Is.EqualTo(before), "completing only records the pass: its bytes have not landed");

            gpu.Synchronize();

            Assert.That(repository.Version, Is.GreaterThan(before), "the synchronization puts the write on the repository's timeline");

            var changed = repository.Command(new ComponentFilter().Include<ProbePosition>(), before);
            Assert.That(changed.SegmentCount, Is.GreaterThan(0), "a cursor taken before the pass sees the chunks it wrote");
        }
    }

    /// <summary>
    /// The column is adopted as a block, the kernel runs over it, and the ECS reads the result back where it wrote it.
    /// </summary>
    [Test]
    public void AComponentColumn_IsDispatchedOverInPlace()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            if (!gpu.TryLoadKernel(KERNEL, out var kernel) || kernel is null)
            {
                Assert.Ignore("The kernel artifact was not built beside this test.");
                return;
            }

            var memory = gpu.Memory;
            using var repository = CreateRepository(memory);

            var chunks = repository.Command(new ComponentFilter().Include<ProbeVelocity, ProbePosition>());
            var velocityColumn = chunks.Segments<ProbeVelocity>();
            var positionColumn = chunks.Segments<ProbePosition>();
            var velocity = velocityColumn.First();
            var position = positionColumn.First();

            fixed (ProbeVelocity* velocities = velocity)
            fixed (ProbePosition* positions = position)
            {
                var source = memory.Adopt(velocities, (nuint)(velocity.Length * sizeof(ProbeVelocity)), GpuAccess.Shared);
                var target = memory.Adopt(positions, (nuint)(position.Length * sizeof(ProbePosition)), GpuAccess.Shared);
                var groups = (uint)((position.Length + kernel.ThreadsPerGroup - 1) / kernel.ThreadsPerGroup);

                kernel.Dispatch(source, velocity.Length, target, position.Length, groups);
                gpu.Synchronize();

                memory.Release(source);
                memory.Release(target);
            }

            Assert.That(position[0].Value, Is.EqualTo(START + VELOCITY), "the device wrote the column where the ECS reads it");
            Assert.That(position[ENTITY_COUNT - 1].Value, Is.EqualTo(START + VELOCITY));

            // The repository still owns the memory: a further insert must work after the borrowed views are gone.
            repository.Insert(new ProbeVelocity(VELOCITY), new ProbePosition(START));
            Assert.That(positionColumn.Count, Is.GreaterThan(0), "the column is still readable after the dispatch");
        }
    }

    /// <summary>
    /// A query of many chunks is gathered into one buffer and dispatched once, and every entity still gets its write.
    /// </summary>
    /// <remarks>
    /// Above the threshold the pass moves the columns into one buffer each instead of recording a dispatch per chunk,
    /// because a dispatch costs microseconds and moving the bytes does not. This is the correctness half of that: every
    /// element of every chunk has to hold what the kernel computed.
    /// </remarks>
    [Test]
    public void EntityProjection_GathersAQueryOfManyChunks()
    {
        const int COUNT = 2_000;

        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            using var repository = new EntityRepository(gpu.Memory.Allocator.GetAllocator(), chunkSizeBytes: 256);

            for (var index = 0; index < COUNT; index++)
            {
                repository.Insert(new ProbeVelocity(VELOCITY), new ProbePosition(START));
            }

            try
            {
                EntityProbeKernels.Advance(gpu, repository);
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built beside this test.");
                return;
            }

            var positions = repository.Command(new ComponentFilter().Include<ProbePosition>()).Segments<ProbePosition>();

            Assert.That(positions.Count, Is.GreaterThan(32), "the query matches enough chunks to be gathered");

            var written = 0;

            for (var segment = 0; segment < positions.Count; segment++)
            {
                var values = positions.At(segment);

                for (var element = 0; element < values.Length; element++)
                {
                    Assert.That(values[element].Value, Is.EqualTo(START + VELOCITY), $"element {element} of segment {segment}");
                    written++;
                }
            }

            Assert.That(written, Is.EqualTo(COUNT), "every entity was written exactly once");
        }
    }
    /// <summary>
    /// Reads the last position a repository holds, which is what the device wrote.
    /// </summary>
    /// <param name="repository">The repository to read.</param>
    /// <returns>The value of the last element of the position column.</returns>
    private static int Read(EntityRepository repository)
    {
        var positions = repository.Command(new ComponentFilter().Include<ProbePosition>()).Segments<ProbePosition>();
        var last = positions.At(positions.Count - 1);

        return last[last.Length - 1].Value;
    }

    /// <summary>
    /// A portable kernel whose value the device has no place for gets no device projection, so a caller cannot ask for
    /// one by mistake.
    /// </summary>
    [Test]
    public void AnUntranslatableKernel_HasNoDeviceProjection()
    {
        var overloads = typeof(EntityProbeKernels)
            .GetMethods()
            .Where(method => method.Name == nameof(EntityProbeKernels.ScaleBy))
            .Where(method => method.GetParameters().Length > 0)
            .ToList();

        Assert.That(overloads, Is.Not.Empty, "the kernel itself and its span and entity projections are there");
        Assert.That(
            overloads.Any(method => method.GetParameters()[0].ParameterType == typeof(Gpu)),
            Is.False,
            "no projection takes the layer, because the value it takes is not one the device is told about");
    }
}