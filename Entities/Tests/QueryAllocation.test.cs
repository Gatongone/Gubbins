namespace Gubbins.Entities.Tests;

/// <summary>
/// Covers what the query path allocates: nothing per frame, and one object when the structure changes.
/// </summary>
[TestFixture]
public class QueryAllocationTests
{
    private record struct Allocated(int Value);

    private static readonly ComponentFilter FILTER = new ComponentFilter().Include<Allocated>();

    /// <summary>
    /// A frame that takes the layout and walks its segments allocates nothing once the match exists.
    /// </summary>
    [Test]
    public void AQueryAndItsSegments_AllocateNothingOnceTheMatchExists()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, 256);

        for (var index = 0; index < 64; index++)
        {
            repository.Insert(new Allocated(index));
        }

        // The first frames build the match and the views; the ones after them are what is measured.
        for (var frame = 0; frame < 16; frame++)
        {
            Walk(repository);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var frame = 0; frame < 100; frame++)
        {
            Walk(repository);
        }

        var after = GC.GetAllocatedBytesForCurrentThread();

        Assert.That((after - before) / 100.0, Is.Zero, "a frame that walks the segments allocates nothing");
    }

    /// <summary>
    /// The frame after a chunk appears pays for the match it did not have, and the ones after it do not.
    /// </summary>
    [Test]
    public void TheFrameAfterAChunkAppears_PaysForTheMatch()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, 128);

        for (var index = 0; index < 8; index++)
        {
            repository.Insert(new Allocated(index));
        }

        Walk(repository);
        Walk(repository);

        var chunks = repository.Command(FILTER).SegmentCount;

        // Fill without asking the query anything, so the next command is the one that sees the new chunk.
        for (var index = 0; index < 256; index++)
        {
            repository.Insert(new Allocated(index));
        }

        var before = GC.GetAllocatedBytesForCurrentThread();

        Walk(repository);

        var rebuilt = GC.GetAllocatedBytesForCurrentThread() - before;

        before = GC.GetAllocatedBytesForCurrentThread();

        for (var frame = 0; frame < 100; frame++)
        {
            Walk(repository);
        }

        var after = GC.GetAllocatedBytesForCurrentThread();

        TestContext.Out.WriteLine($"rebuild after a new chunk: {rebuilt} bytes");
        TestContext.Out.WriteLine($"steady state per frame: {(after - before) / 100.0} bytes");

        Assert.That((after - before) / 100.0, Is.Zero, "the frames after the rebuild allocate nothing again");
        Assert.That(rebuilt, Is.GreaterThan(0), "the frame that saw the new chunk built the match it did not have");
    }

    /// <summary>
    /// Takes the layout of a filter and walks every element of it.
    /// </summary>
    /// <param name="repository">The repository to query.</param>
    private static void Walk(EntityRepository repository)
    {
        var chunks = repository.Command(FILTER);
        var segments = chunks.Segments<Allocated>();
        var count = 0;

        foreach (var segment in segments)
        {
            count += segment.Length;
        }

        foreach (var element in chunks.Segments<Allocated>().Elements)
        {
            count += element.Value;
        }

        _ = count + chunks.SegmentCount + segments.ElementCount;
    }
}
