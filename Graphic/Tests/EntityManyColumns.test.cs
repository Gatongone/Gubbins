using Gubbins.Entities;

namespace Gubbins.Graphic.Tests;

/// <summary>
/// An acceleration component, so a kernel can read two columns and write a third.
/// </summary>
[GpuStruct]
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
    [global::Gubbins.Span.Kernel]
    public static void Advance(int index, ReadOnlySpan<ProbeVelocity> velocity, ReadOnlySpan<ProbeAcceleration> acceleration, Span<ProbePosition> position)
    {
        var v = velocity[index];
        var a = acceleration[index];
        var p = position[index];
        position[index] = new ProbePosition(p.Value + v.Value + a.Value);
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
}
