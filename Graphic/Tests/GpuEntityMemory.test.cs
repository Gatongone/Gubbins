using Gubbins.Entities;

namespace Gubbins.Graphic.Tests;

/// <summary>
/// A component used here to prove that a chunk column can be handed to the device without a copy.
/// </summary>
public struct ColumnProbe
{
    /// <summary>A value that identifies the element.</summary>
    public int Value;
}

/// <summary>
/// Covers the step between the entity storage and the dispatch: a chunk column is adopted as a block the device binds,
/// over the same bytes the ECS writes, and releasing the view does not free the chunk.
/// </summary>
/// <remarks>
/// These tests need a device but no kernel, so they run wherever <see cref="Gpu.TryCreate"/> succeeds. The dispatch
/// itself needs an artifact a build produces and is covered where the machinery exists.
/// </remarks>
public sealed unsafe class GpuEntityMemoryTests
{
    private const int CHUNK_SIZE = 1024;
    private const int ENTITY_COUNT = 16;

    private static EntityRepository CreateRepository(GpuMemory memory)
    {
        // The repository allocates every chunk from the allocator it is given, so passing the layer's own allocator is
        // what puts the columns in memory the device can read.
        var repository = new EntityRepository(memory.Allocator.GetAllocator(), chunkSizeBytes: CHUNK_SIZE);
        for (var i = 0; i < ENTITY_COUNT; i++)
        {
            repository.Insert(new ColumnProbe { Value = i });
        }

        return repository;
    }

    /// <summary>
    /// The column the ECS writes is the memory the device reads: adopting it costs a lookup, not a copy.
    /// </summary>
    [Test]
    public void AComponentColumn_IsAdoptedAsADeviceBlock()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            var memory = gpu.Memory;
            using var repository = CreateRepository(memory);

            var chunks = repository.Command(new ComponentFilter().Include<ColumnProbe>());
            using var column = chunks.GetLayout<ColumnProbe>();
            var span = column.Segments[0];

            fixed (ColumnProbe* data = span)
            {
                var length = (nuint)(span.Length * sizeof(ColumnProbe));
                var block = memory.Adopt(data, length, GpuAccess.Shared);

                Assert.That(block.Length, Is.EqualTo(length), "the block is exactly the column");
                Assert.That((nint)block.Storage.Host, Is.EqualTo((nint)data), "the block starts where the column starts");
                Assert.That(block.IsCpuReadable, Is.True, "the column is memory the central processor wrote");
                Assert.That(block.Storage.IsShared, Is.True, "a component column has to be reachable by both processors");

                memory.Release(block);

                // The block borrowed the bytes: releasing it must not return the chunk to the allocator.
                Assert.That(span[0].Value, Is.EqualTo(0), "the column still holds what the ECS wrote");
                Assert.That(span[ENTITY_COUNT - 1].Value, Is.EqualTo(ENTITY_COUNT - 1));
            }
        }
    }

    /// <summary>
    /// Memory this layer did not allocate is refused rather than silently bound to a device address that does not exist.
    /// </summary>
    [Test]
    public void Adopt_RefusesMemoryTheLayerDidNotAllocate()
    {
        if (!Gpu.TryCreate(out var gpu) || gpu is null)
        {
            Assert.Ignore("This machine has no device the layer can use.");
            return;
        }

        using (gpu)
        {
            var managed = new int[16];

            fixed (int* data = managed)
            {
                var pointer = data;
                var length = (nuint)(managed.Length * sizeof(int));

                Assert.That(
                    () => gpu.Memory.Adopt(pointer, length, GpuAccess.Shared),
                    Throws.ArgumentException,
                    "a managed array is not inside a segment of the layer's allocator");
            }
        }
    }
}
