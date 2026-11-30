using Gubbins.Entities;

namespace Gubbins.Graphic.Tests;

/// <summary>
/// An acceleration component, so a kernel can read two columns and write a third.
/// </summary>
[Component]
public struct ProbeAcceleration
{
    /// <summary>The acceleration along one axis.</summary>
    public int Value;

    /// <summary>Creates an acceleration from its value.</summary>
    /// <param name="value">The acceleration along one axis.</param>
    public ProbeAcceleration(int value) => Value = value;
}

/// <summary>
/// A kernel that binds three columns, which is the shape a system needs when it reads two and writes one.
/// </summary>
public static partial class EntityManyKernels
{
    /// <summary>
    /// Adds the velocity and the acceleration of every entity to its position.
    /// </summary>
    /// <param name="index">The element index.</param>
    /// <param name="velocity">The first column read.</param>
    /// <param name="acceleration">The second column read.</param>
    /// <param name="position">The column written.</param>
    [global::Gubbins.Span.Pass]
    public static void Advance(int index, ReadOnlySpan<ProbeVelocity> velocity, ReadOnlySpan<ProbeAcceleration> acceleration, Span<ProbePosition> position)
    {
        var v = velocity[index];
        var a = acceleration[index];
        var p = position[index];
        position[index] = new ProbePosition(p.Value + v.Value + a.Value);
    }
}

/// <summary>
/// A gravity component, so a kernel can read three columns and write a fourth.
/// </summary>
[Component]
public struct ProbeGravity
{
    /// <summary>The gravity along one axis.</summary>
    public int Value;

    /// <summary>Creates a gravity from its value.</summary>
    /// <param name="value">The gravity along one axis.</param>
    public ProbeGravity(int value) => Value = value;
}

/// <summary>
/// A gain component, so a kernel can take one as the value every element is computed with.
/// </summary>
[Component]
public struct ProbeGain
{
    /// <summary>The gain every element is scaled by.</summary>
    public int Value;

    /// <summary>Creates a gain from its value.</summary>
    /// <param name="value">The gain along one axis.</param>
    public ProbeGain(int value) => Value = value;
}

/// <summary>
/// A kernel that binds four columns, which is the shape a system needs when it reads three and writes one.
/// </summary>
public static partial class EntityManyKernels
{
    /// <summary>
    /// Adds the velocity, the acceleration and the gravity of every entity to its position.
    /// </summary>
    /// <param name="index">The element index.</param>
    /// <param name="velocity">The first column read.</param>
    /// <param name="acceleration">The second column read.</param>
    /// <param name="gravity">The third column read.</param>
    /// <param name="position">The column written.</param>
    [global::Gubbins.Span.Pass]
    public static void AdvanceAll(int index, ReadOnlySpan<ProbeVelocity> velocity, ReadOnlySpan<ProbeAcceleration> acceleration, ReadOnlySpan<ProbeGravity> gravity, Span<ProbePosition> position)
    {
        var v = velocity[index];
        var a = acceleration[index];
        var g = gravity[index];
        var p = position[index];
        position[index] = new ProbePosition(p.Value + v.Value + a.Value + g.Value);
    }

    /// <summary>
    /// Adds the velocity of every entity to its position, scaled by the gain it takes as one value.
    /// </summary>
    /// <param name="index">The element index.</param>
    /// <param name="velocity">The column read.</param>
    /// <param name="position">The column written.</param>
    /// <param name="gain">The gain every element is scaled by.</param>
    [global::Gubbins.Span.Pass]
    public static void Gain(int index, ReadOnlySpan<ProbeVelocity> velocity, Span<ProbePosition> position, in ProbeGain gain)
    {
        var v = velocity[index];
        var p = position[index];
        position[index] = new ProbePosition(p.Value + v.Value * gain.Value);
    }
}

/// <summary>
/// Covers the entity projection of a kernel that binds more than two columns.
/// </summary>
public sealed class EntityManyColumnsTests
{
    private const int CHUNK_SIZE = 1024;
    private const int ENTITY_COUNT = 16;

    /// <summary>
    /// The generated device projection binds all three columns where they lie.
    /// </summary>
    [Test]
    public void EntityProjection_DispatchesOverThreeColumns()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            var memory = gpu.Memory;
            using var repository = new EntityRepository(memory.Allocator.GetAllocator(), chunkSizeBytes: CHUNK_SIZE);

            for (var i = 0; i < ENTITY_COUNT; i++)
            {
                repository.Insert(new ProbeVelocity(2), new ProbeAcceleration(3), new ProbePosition(10));
            }

            try
            {
                EntityManyKernels.Advance(gpu, repository);
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built for this backend.");
                return;
            }

            var chunks = repository.Command(new ComponentFilter().Include<ProbePosition>());
            using var column = chunks.GetLayout<ProbePosition>();
            var span = column.Segments[0];

            Assert.That(span[0].Value, Is.EqualTo(15), "both read columns reached the kernel and the result came back");
            Assert.That(span[ENTITY_COUNT - 1].Value, Is.EqualTo(15));
        }
    }

    /// <summary>
    /// The generated device projection binds four columns, which is one more than the pair the entity dispatch started
    /// with, and the block the counts live in carries a word for each of them.
    /// </summary>
    [Test]
    public void EntityProjection_DispatchesOverFourColumns()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            var memory = gpu.Memory;
            using var repository = new EntityRepository(memory.Allocator.GetAllocator(), chunkSizeBytes: CHUNK_SIZE);

            for (var i = 0; i < ENTITY_COUNT; i++)
            {
                repository.Insert(new ProbeVelocity(2), new ProbeAcceleration(3), new ProbeGravity(4), new ProbePosition(10));
            }

            try
            {
                EntityManyKernels.AdvanceAll(gpu, repository);
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built for this backend.");
                return;
            }

            var chunks = repository.Command(new ComponentFilter().Include<ProbePosition>());
            using var column = chunks.GetLayout<ProbePosition>();
            var span = column.Segments[0];

            Assert.That(span[0].Value, Is.EqualTo(19), "every read column reached the kernel and the result came back");
            Assert.That(span[ENTITY_COUNT - 1].Value, Is.EqualTo(19));
        }
    }

    /// <summary>
    /// The generated projection of a kernel that takes a value gives every dispatch of the pass that value, without
    /// staging it through a buffer.
    /// </summary>
    [Test]
    public void EntityProjection_DispatchesWithTheValueItIsGiven()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            var memory = gpu.Memory;
            using var repository = new EntityRepository(memory.Allocator.GetAllocator(), chunkSizeBytes: CHUNK_SIZE);

            for (var i = 0; i < ENTITY_COUNT; i++)
            {
                repository.Insert(new ProbeVelocity(2), new ProbePosition(10));
            }

            try
            {
                EntityManyKernels.Gain(gpu, repository, new ProbeGain(3));
            }
            catch (GpuExecutionException)
            {
                Assert.Ignore("The kernel artifact was not built for this backend.");
                return;
            }

            var chunks = repository.Command(new ComponentFilter().Include<ProbePosition>());
            using var column = chunks.GetLayout<ProbePosition>();
            var span = column.Segments[0];

            Assert.That(span[0].Value, Is.EqualTo(16), "the value every element is computed with reached the kernel");
            Assert.That(span[ENTITY_COUNT - 1].Value, Is.EqualTo(16));
        }
    }
}
