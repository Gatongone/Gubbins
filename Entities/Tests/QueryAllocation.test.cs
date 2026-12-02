namespace Gubbins.Entities.Tests;

/// <summary>
/// Covers what the query path allocates: nothing per frame, and one object when the structure changes.
/// </summary>
[TestFixture]
public class QueryAllocationTests
{
    private record struct Allocated(int Value);

    private record struct Counted(int Value);

    private static readonly ComponentFilter FILTER = new ComponentFilter().Include<Allocated>();

    private static readonly ComponentFilter PAIR_FILTER = new ComponentFilter().Include<Allocated, Counted>();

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
    /// Every traversal the layer hands out allocates nothing once the match exists: both element walks of either view,
    /// the walks of several columns at once, and the parallel dispatch over the segments.
    /// </summary>
    [Test]
    public void EveryTraversal_AllocatesNothingOnceTheMatchExists()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, 256);

        for (var index = 0; index < 256; index++)
        {
            repository.Insert(new Allocated(index), new Counted(index));
        }

        var chunks = repository.Command(PAIR_FILTER);
        var readOnly = repository.Query(PAIR_FILTER);

        Assert.That(chunks.SegmentCount, Is.GreaterThan(1), "the traversals are measured over more than one chunk");

        AssertNothing("a ForEach of two columns", () => chunks.ForEach(static (in Entity entity, ref Allocated allocated, ref Counted counted) => counted.Value += allocated.Value));
        AssertNothing("a read-only ForEach of two columns", () => readOnly.ForEach(static (in Entity entity, in Allocated allocated, in Counted counted) => { }));
        AssertNothing("an element walk", () => WalkEveryElement(chunks));
        AssertNothing("an element walk of two columns", () => WalkEveryElementPair(chunks));
        AssertNothing("a read-only element walk", () => WalkEveryElement(readOnly));
        AssertNothing("a read-only element walk of two columns", () => WalkEveryElementPair(readOnly));
        AssertNothing("a parallel dispatch", () => Dispatch(chunks.Segments<Counted>()));
        AssertNothing("a read-only parallel dispatch", () => Dispatch(readOnly.Segments<Counted>()));
    }

    /// <summary>
    /// Warms a traversal up and then asserts that repeating it leaves the heap where it was.
    /// </summary>
    /// <param name="label">What is being walked.</param>
    /// <param name="action">The traversal a frame runs.</param>
    private static void AssertNothing(string label, Action action)
    {
        for (var index = 0; index < 16; index++)
        {
            action();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var index = 0; index < 100; index++)
        {
            action();
        }

        var allocated = (GC.GetAllocatedBytesForCurrentThread() - before) / 100.0;

        Assert.That(allocated, Is.Zero, $"{label} allocated {allocated} bytes a call");
    }

    private static void WalkEveryElement(ChunkLayout chunks)
    {
        var total = 0;

        foreach (var element in chunks.Elements<Counted>())
        {
            total += element.Value;
        }

        _ = total;
    }

    private static void WalkEveryElement(ReadOnlyChunkLayout chunks)
    {
        var total = 0;

        foreach (var element in chunks.Elements<Counted>())
        {
            total += element.Value;
        }

        _ = total;
    }

    private static void WalkEveryElementPair(ChunkLayout chunks)
    {
        var total = 0;

        foreach (var pair in chunks.Elements<Allocated, Counted>())
        {
            total++;
        }

        _ = total;
    }

    private static void WalkEveryElementPair(ReadOnlyChunkLayout chunks)
    {
        var total = 0;

        foreach (var pair in chunks.Elements<Allocated, Counted>())
        {
            total++;
        }

        _ = total;
    }

    private static void Dispatch(ChunkSegments<Counted> values)
        => values.ApplyParallel(1, static (Span<Counted> span, int state) =>
        {
            for (var index = 0; index < span.Length; index++)
            {
                span[index].Value += state;
            }
        });

    private static void Dispatch(ReadOnlyChunkSegments<Counted> values)
        => values.ApplyParallel(1, static (ReadOnlySpan<Counted> span, int state) => _ = span.Length + state);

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