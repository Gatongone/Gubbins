using System.Runtime.InteropServices;

namespace Gubbins.Entities.Tests;

internal static class SegmentHelpers
{
    /// <summary>
    /// Collects the entity indexes of a view, which is what a query test asserts about.
    /// </summary>
    /// <param name="entities">The entities the query matched.</param>
    public static List<int> IndexesOf(ReadOnlyChunkSegments<Entity> entities)
    {
        var indexes = new List<int>();

        foreach (var entity in entities.Elements)
        {
            indexes.Add(entity.Index);
        }

        return indexes;
    }
}

[TestFixture]
public class EntityQueryTests
{
    private record struct CompA(int Value);

    private record struct CompB(int Value);

    private record struct CompC(int Value);

    [StructLayout(LayoutKind.Sequential, Size = 4096)]
    private struct HugeComp
    {
        public byte Marker;
    }

    [Test]
    public void Query_WithSingleGenericContext_ShouldMatchAllArchetypesContainingComponent()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);

        var onlyA1 = repository.Insert(new CompA { Value = 1 });
        var onlyA2 = repository.Insert(new CompA { Value = 2 });
        var withAb = repository.Insert(new CompA { Value = 3 }, new CompB { Value = 30 });
        var filter = new ComponentFilter().Include<CompA>();
        var chunks = repository.Query(filter);
        var entities = chunks.Segments<Entity>();
        var values = chunks.Segments<Entity>();

        Assert.Multiple(() =>
        {
            Assert.That(entities.Elements.Count, Is.EqualTo(3));
            Assert.That(values.Elements.Count, Is.EqualTo(3));
            CollectionAssert.AreEquivalent(new[] { onlyA1.Index, onlyA2.Index, withAb.Index }, SegmentHelpers.IndexesOf(entities));
        });
    }

    [Test]
    public void Query_WithIncludeExclude_ShouldFilterExpectedArchetype()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);

        var target = repository.Insert(new CompA { Value = 1 }, new CompB { Value = 10 });
        repository.Insert(new CompA { Value = 2 }, new CompB { Value = 20 }, new CompC { Value = 200 });
        repository.Insert(new CompA { Value = 3 });

        var filter = new ComponentFilter().Include<CompA>().Include<CompB>().Exclude<CompC>();
        var chunks = repository.Query(filter);
        var entities = chunks.Segments<Entity>();
        var valuesA = chunks.Segments<CompA>();

        Assert.Multiple(() =>
        {
            Assert.That(entities.Elements.Count, Is.EqualTo(1));
            Assert.That(valuesA.Elements.Count, Is.EqualTo(1));
            Assert.That(entities.Count, Is.EqualTo(1), "only the matching chunk is visited");
            Assert.That(valuesA.Elements.At(0).Value, Is.EqualTo(1));
        });
    }

    [Test]
    public void Query_ShouldAggregateAllChunksForSameArchetype()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        var insertedIndexes = new List<int>();

        for (var i = 0; i < 10; i++)
        {
            var entity = repository.Insert(new HugeComp { Marker = (byte)i });
            insertedIndexes.Add(entity.Index);
        }

        var filter = new ComponentFilter().Include<HugeComp>();
        var chunks = repository.Query(filter);
        var entities = chunks.Segments<Entity>();
        var values = chunks.Segments<HugeComp>();

        Assert.Multiple(() =>
        {
            Assert.That(entities.Elements.Count, Is.EqualTo(10));
            Assert.That(values.Elements.Count, Is.EqualTo(10));
            Assert.That(entities.Count, Is.GreaterThan(1));
            CollectionAssert.AreEquivalent(insertedIndexes, SegmentHelpers.IndexesOf(entities));
        });
    }

    [Test]
    public void Get_InvalidIndex_ShouldThrow()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        repository.Insert(new CompA { Value = 1 });

        Assert.Throws<IndexOutOfRangeException>(() => _ = repository.GetRecord(-1));
        Assert.Throws<IndexOutOfRangeException>(() => _ = repository.GetRecord(10));
    }
}