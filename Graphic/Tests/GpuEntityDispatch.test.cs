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
            var span = column[0];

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

            EntityKernelPass pass;
            try
            {
                pass = EntityProbeKernels.BeginAdvance(gpu, repository);
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built beside this test.");
                return;
            }

            Assert.That(repository.Version, Is.EqualTo(before), "recording the work does not say it happened");

            pass.Complete();

            Assert.That(repository.Version, Is.GreaterThan(before), "completing puts the write on the repository's timeline");

            var changed = repository.Command(new ComponentFilter().Include<ProbePosition>(), before);
            Assert.That(changed.Count, Is.GreaterThan(0), "a cursor taken before the pass sees the chunks it wrote");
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
            var velocity = velocityColumn[0];
            var position = positionColumn[0];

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
    /// A frame records several passes and waits once: both writes land, and both are on the repository's timeline.
    /// </summary>
    /// <remarks>
    /// This is the shape a frame pays for. A pass completed on its own waits for its dispatches, so a frame of several
    /// kernels would pay one round trip each; the passes were recorded in order into one submission, so one wait covers
    /// all of them and only then do the writes reach the repositories.
    /// </remarks>
    [Test]
    public void EntityProjection_CompletesSeveralPassesWithOneWait()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            using var first = CreateRepository(gpu.Memory);
            using var second = CreateRepository(gpu.Memory);
            var firstBefore = first.Version;
            var secondBefore = second.Version;

            var passes = new EntityKernelPass[2];

            try
            {
                passes[0] = EntityProbeKernels.BeginAdvance(gpu, first);
                passes[1] = EntityProbeKernels.BeginAdvance(gpu, second);
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built beside this test.");
                return;
            }

            Assert.Multiple(() =>
            {
                Assert.That(first.Version, Is.EqualTo(firstBefore), "recording both passes stamped neither");
                Assert.That(second.Version, Is.EqualTo(secondBefore));
            });

            EntityKernelPass.CompleteAll(gpu, passes);

            Assert.Multiple(() =>
            {
                Assert.That(first.Version, Is.GreaterThan(firstBefore), "the one wait put the first write on the timeline");
                Assert.That(second.Version, Is.GreaterThan(secondBefore), "and the second with it");
                Assert.That(first.Command(new ComponentFilter().Include<ProbePosition>(), firstBefore).Count, Is.GreaterThan(0));
                Assert.That(second.Command(new ComponentFilter().Include<ProbePosition>(), secondBefore).Count, Is.GreaterThan(0));
            });

            Assert.That(Read(first), Is.EqualTo(START + VELOCITY), "the first column holds what the device wrote");
            Assert.That(Read(second), Is.EqualTo(START + VELOCITY), "and so does the second");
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
        var last = positions[positions.Count - 1];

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