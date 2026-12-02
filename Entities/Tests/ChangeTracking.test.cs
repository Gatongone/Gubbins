namespace Gubbins.Entities.Tests;

[TestFixture]
public class ChangeTrackingTests
{
    private record struct CompA(int Value);

    private record struct CompB(int Value);

    /// <summary>
    /// Creates a repository whose 128-byte chunks hold ten <see cref="CompA"/> entities, so twenty inserts fill two
    /// chunks and a write can target one of them.
    /// </summary>
    private static EntityRepository CreateTwoChunkRepository(out List<Entity> entities)
    {
        var repository = new EntityRepository(TestAllocator.Shared, 128);
        entities = new List<Entity>(20);
        for (var i = 0; i < 20; i++)
        {
            entities.Add(repository.Insert(new CompA(i)));
        }

        return repository;
    }

    [Test]
    public void Command_WithoutChangeFilter_ShouldReturnEveryChunk()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        repository.Insert(new CompA(1));
        repository.Insert(new CompB(2));

        var chunks = repository.Query(new ComponentFilter().Include<CompA>());

        Assert.That(chunks.SegmentCount, Is.EqualTo(1));
    }

    [Test]
    public void Update_ShouldStampOnlyTheChunkItWrites()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        var target = repository.Insert(new CompA(1));
        repository.Insert(new CompB(2));

        var before = repository.Version;
        repository.Update(target, new CompA(9));

        var written = repository.Query(new ComponentFilter().Include<CompA>(), before);
        var untouched = repository.Query(new ComponentFilter().Include<CompB>(), before);

        Assert.Multiple(() =>
        {
            Assert.That(written.SegmentCount, Is.EqualTo(1));
            Assert.That(untouched.SegmentCount, Is.EqualTo(0));
        });
    }

    [Test]
    public void Insert_ShouldStampTheNewChunk()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);

        var before = repository.Version;
        repository.Insert(new CompA(1));

        var chunks = repository.Query(new ComponentFilter().Include<CompA>(), before);

        Assert.That(chunks.SegmentCount, Is.EqualTo(1));
    }

    [Test]
    public void Delete_ShouldStampTheChunkItCompacts()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        var target = repository.Insert(new CompA(1));
        repository.Insert(new CompA(2));

        var before = repository.Version;
        repository.Delete(target);

        var chunks = repository.Query(new ComponentFilter().Include<CompA>(), before);
        var entities = chunks.Segments<Entity>();

        Assert.Multiple(() =>
        {
            Assert.That(chunks.SegmentCount, Is.EqualTo(1));
            Assert.That(entities.Elements.Count, Is.EqualTo(1));
        });
    }

    [Test]
    public void ReadOnlyQuery_ShouldNotStamp_WhileWriteQueryShould()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        repository.Insert(new CompA(1));
        var filter = new ComponentFilter().Include<CompA>();
        var before = repository.Version;

        {

            var readOnly = repository.Query(filter);
            var components = readOnly.Segments<CompA>();
            Assert.That(components.Elements.Count, Is.EqualTo(1));
        }

        Assert.That(repository.Query(filter, before).SegmentCount, Is.EqualTo(0), "A read-only query must not make a chunk hot.");
        {
            var writable = repository.Command(filter);
            var components = writable.Segments<CompA>();
            Assert.That(components.Elements.Count, Is.EqualTo(1));
        }

        Assert.That(repository.Query(filter, before).SegmentCount, Is.EqualTo(1), "A write query must make its chunks hot.");
    }

    [Test]
    public void ChangedSince_ShouldSkipColdChunksOfTheSameArchetype()
    {
        // A 128-byte chunk holds ten CompA entities, so twenty inserts fill two chunks of one archetype.
        using var repository = new EntityRepository(TestAllocator.Shared, 128);
        var filter = new ComponentFilter().Include<CompA>();
        var entities = new List<Entity>();
        for (var i = 0; i < 20; i++)
        {
            entities.Add(repository.Insert(new CompA(i)));
        }

        var before = repository.Version;

        // One entity of the second chunk changes; the first chunk stays cold.
        repository.Update(entities[15], new CompA(150));

        var all = repository.Query(filter);
        var hot = repository.Query(filter, before);
        var values = hot.Segments<CompA>();

        Assert.Multiple(() =>
        {
            Assert.That(all.SegmentCount, Is.EqualTo(2));
            Assert.That(hot.SegmentCount, Is.EqualTo(1));
            Assert.That(values.Elements.Count, Is.EqualTo(10));
            Assert.That(values.Elements.At(5).Value, Is.EqualTo(150));
        });
    }

    /// <summary>
    /// A position in the write timeline belongs to the caller and lives in a field of its own: capture the clock before
    /// a pass, filter with the value the previous pass captured, then keep the value this pass started at.
    /// </summary>
    [Test]
    public void CapturedPosition_ShouldYieldOnlyWhatWasWrittenSinceThePreviousPass()
    {
        using var repository = CreateTwoChunkRepository(out var entities);
        var filter = new ComponentFilter().Include<CompA>();
        var since = 0L;

        var current = repository.Version;
        var first = repository.Query(filter, since);
        since = current;

        Assert.That(first.SegmentCount, Is.EqualTo(2), "The first pass sees both chunks that already exist.");

        current = repository.Version;
        var second = repository.Query(filter, since);
        since = current;

        Assert.That(second.SegmentCount, Is.EqualTo(0), "Nothing was written since, so nothing is yielded.");

        // No mark is needed before the write: the write itself moves the clock past the captured position.
        repository.Update(entities[15], new CompA(150));

        var third = repository.Query(filter, since);
        var values = third.Segments<CompA>();

        Assert.Multiple(() =>
        {
            Assert.That(third.SegmentCount, Is.EqualTo(1), "Only the chunk the update touched is yielded.");
            Assert.That(values.ElementCount, Is.EqualTo(10));
        });
    }

    /// <summary>
    /// The captured value decides what a pass sees, so a write that lands after the capture is selected by the next
    /// pass even though the pass that captured ran before it.
    /// </summary>
    [Test]
    public void CapturedPosition_ShouldSeeAWriteThatHappensAfterTheCapture()
    {
        using var repository = CreateTwoChunkRepository(out var entities);
        var filter = new ComponentFilter().Include<CompA>();

        var since = repository.Version;

        repository.Update(entities[0], new CompA(1));

        var chunks = repository.Query(filter, since);
        var bodies = chunks.Segments<Entity>();

        Assert.Multiple(() =>
        {
            Assert.That(chunks.SegmentCount, Is.EqualTo(1), "Only the chunk the write touched is yielded.");
            Assert.That(bodies.ElementCount, Is.GreaterThan(0), "the written chunk is matched by the change query");
        });
    }

    /// <summary>
    /// Zero means "nothing observed yet", so clearing the position replays everything that still exists.
    /// </summary>
    [Test]
    public void ClearedPosition_ShouldYieldEverythingAgain()
    {
        using var repository = CreateTwoChunkRepository(out _);
        var filter = new ComponentFilter().Include<CompA>();
        var since = repository.Version;

        Assert.That(repository.Query(filter, since).SegmentCount, Is.EqualTo(0), "Everything was written before the position.");

        since = 0;

        Assert.That(repository.Query(filter, since).SegmentCount, Is.EqualTo(2), "From the beginning, every matching chunk is yielded again.");
    }

    /// <summary>
    /// Iterating the writable view stamps its chunks at a version newer than the one the caller captured, so the caller's
    /// own write is selected by its next pass: a write is observed at least once, including by the code that made it.
    /// </summary>
    [Test]
    public void WriteAccess_ShouldBeSelectedByTheNextPassOfTheSameCaller()
    {
        using var repository = CreateTwoChunkRepository(out _);
        var filter = new ComponentFilter().Include<CompA>();

        var since = repository.Version;

        var values = repository.Command(filter).Segments<CompA>();
        {
            foreach (ref var value in values.Elements)
            {
                value.Value += 1;
            }
        }

        Assert.That(repository.Query(filter, since).SegmentCount, Is.EqualTo(2), "Both chunks were stamped after the captured position.");
    }

    [Test]
    public void ChangedSince_ShouldFilterDisabledEntities()
    {
        using var repository = CreateTwoChunkRepository(out var entities);
        var filter = new ComponentFilter().Include<CompA>();

        var since = repository.Version;

        repository.Disable(entities[0]);

        var chunks = repository.Query(filter, since);
        var values = chunks.Segments<CompA>();

        Assert.Multiple(() =>
        {
            Assert.That(chunks.SegmentCount, Is.EqualTo(1), "Only the chunk the move touched is yielded.");
            Assert.That(values.ElementCount, Is.EqualTo(9), "The disabled entity left that chunk for the disabled archetype.");
        });
    }

    [Test]
    public void NextVersion_ShouldMarkAnExplicitPointInTheTimeline()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        var filter = new ComponentFilter().Include<CompA>();

        repository.Insert(new CompA(1));
        var mark = repository.NextVersion();

        {

            var nothingYet = repository.Query(filter, mark);
            Assert.That(nothingYet.SegmentCount, Is.EqualTo(0), "Nothing has been written after the mark.");
        }

        // Writes move the clock themselves, so they land after the mark without any further call.
        repository.Insert(new CompA(2));

        Assert.Multiple(() =>
        {
            Assert.That(repository.Version, Is.GreaterThan(mark));
            Assert.That(repository.Query(filter, mark).SegmentCount, Is.EqualTo(1));
        });
    }
}