namespace Gubbins.Entities.Tests;

[TestFixture]
public class QueryCommandSeparationTests
{
    private record struct CompA(int Value);

    private record struct CompB(int Value);

    [Test]
    public void QueryRole_ShouldHandOutOnlyTheReadOnlyView()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        repository.Insert(new CompA(1));
        var filter = new ComponentFilter().Include<CompA>();

        // The declared type is the contract: the query role cannot reach a writable ChunkLayout at all.
        IEntityQuery query = repository;

        // Capture the version the insert stamped, then move the clock so a view that declares write access becomes
        // distinguishable from one that does not.
        var before = repository.Version;

        ReadOnlyChunkLayout chunks = query.Query(filter);
        var values = chunks.Segments<CompA>();

        Assert.Multiple(() =>
        {
            Assert.That(values.Count, Is.EqualTo(1));
            Assert.That(
                repository.Query(filter, before).SegmentCount,
                Is.EqualTo(0),
                "The query role must not mark the chunk as written.");
        });
    }

    [Test]
    public void CommandRole_ShouldHandOutTheWritableViewAndStampIt()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        repository.Insert(new CompA(1));
        var filter = new ComponentFilter().Include<CompA>();

        // The declared type is the contract: the command role reaches the writable view.
        IEntityCommand command = repository;

        var before = repository.Version;

        ChunkLayout chunks = command.Command(filter);
        var values = chunks.Segments<CompA>();
        {
            foreach (ref var value in values.Elements)
            {
                value.Value++;
                break;
            }
        }

        var check = repository.Query(filter);
        var checkedValues = check.Segments<CompA>();

        Assert.Multiple(() =>
        {
            Assert.That(
                repository.Query(filter, before).SegmentCount,
                Is.EqualTo(1),
                "The command role's view marks the chunk as written.");
            Assert.That(checkedValues.Elements.At(0).Value, Is.EqualTo(2));
        });
    }

    [Test]
    public void CommandRole_ShouldMutateStructureWhileQueryRoleObserves()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);
        IEntityCommand command = repository;
        IEntityQuery query = repository;
        var filter = new ComponentFilter().Include<CompA>();

        var entity = command.Insert(new CompA(1));
        command.Update(entity.Index, new CompA(2));
        command.SetEnabled(entity, false);

        var hidden = query.Query(filter);
        var hiddenValues = hidden.Segments<CompA>();
        {
            Assert.That(hiddenValues.ElementCount, Is.Zero, "A disabled entity is invisible to the query role.");
        }

        command.SetEnabled(entity, true);
        command.AddComponent(entity, new CompB(3));

        var chunks = query.Query(new ComponentFilter().Include<CompA>().Include<CompB>());
        var values = chunks.Segments<CompA>();

        Assert.Multiple(() =>
        {
            Assert.That(query.Contains(entity), Is.True);
            Assert.That(query.Count, Is.EqualTo(1));
            Assert.That(values.Count, Is.EqualTo(1));
            Assert.That(values.Elements.At(0).Value, Is.EqualTo(2));
        });
    }
}