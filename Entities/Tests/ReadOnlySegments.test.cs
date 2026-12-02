namespace Gubbins.Entities.Tests;

/// <summary>
/// Covers the read-only segment view: it walks the segments the write view walks, in the same order and from the same
/// place, and the components it hands out are read-only.
/// </summary>
[TestFixture]
public sealed class ReadOnlySegmentsTests
{
    private const int CHUNK_SIZE = 64;

    private const int ENTITY_COUNT = 200;

    private record struct Value(int Number);

    private static readonly ComponentFilter VALUE_FILTER = new ComponentFilter().Include<Value>();

    private static EntityRepository CreateRepository()
    {
        var repository = new EntityRepository(TestAllocator.Shared, CHUNK_SIZE);

        for (var i = 0; i < ENTITY_COUNT; i++)
        {
            repository.Insert(new Value(i));
        }

        return repository;
    }

    /// <summary>
    /// The read-only view is the write one narrowed, so it walks the same segments rather than building a second order
    /// of its own.
    /// </summary>
    [Test]
    public void TheReadOnlyView_WalksTheSameSegmentsInTheSameOrder()
    {
        using var repository = CreateRepository();

        var writable = repository.Command(VALUE_FILTER).Segments<Value>();
        var readable = repository.Query(VALUE_FILTER).Segments<Value>();

        Assert.That(readable.Count, Is.EqualTo(writable.Count), "both views hold the same segments");

        Assert.That(readable.Count, Is.GreaterThan(1), "the repository holds more than one chunk");

        var written = new List<int>();
        foreach (var segment in writable)
        {
            written.Add(segment[0].Number);
        }

        var read = new List<int>();
        foreach (var segment in readable)
        {
            read.Add(segment[0].Number);
        }

        Assert.That(read, Is.EqualTo(written), "the segments are handed out in the same order");
    }

    /// <summary>
    /// The indexer resolves a segment from the cached match, so it names the same chunk in the read-only view as in the
    /// write one without a walk.
    /// </summary>
    [Test]
    public void TheReadOnlyIndexer_ResolvesTheSegmentTheWriteIndexerDoes()
    {
        using var repository = CreateRepository();

        var writable = repository.Command(VALUE_FILTER).Segments<Value>();
        var readable = repository.Query(VALUE_FILTER).Segments<Value>();

        Assert.That(readable.ElementCount, Is.EqualTo(writable.ElementCount), "both views hold the same entities");

        for (var index = 0; index < writable.Count; index++)
        {
            ReadOnlySpan<Value> read = readable[index];
            Span<Value> written = writable[index];

            Assert.That(read.Length, Is.EqualTo(written.Length), "the segment holds the same number of entities");

            for (var element = 0; element < read.Length; element++)
            {
                Assert.That(read[element].Number, Is.EqualTo(written[element].Number), "the segment holds the same entities");
            }
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => _ = readable[writable.Count]);
    }

    /// <summary>
    /// A worker takes the part of the range it owns by starting its cursor on the segment it was given, which the
    /// read-only view has to resolve the same way the write view does.
    /// </summary>
    [Test]
    public void From_StartsTheReadOnlyWalkOnTheSegmentItIsGiven()
    {
        using var repository = CreateRepository();

        var readable = repository.Query(VALUE_FILTER).Segments<Value>();

        Assert.That(readable.Count, Is.GreaterThan(2), "the repository holds more than two chunks");

        var expected = new List<int>();
        for (var index = 2; index < readable.Count; index++)
        {
            expected.Add(readable[index][0].Number);
        }

        var cursor = readable.From(2);
        var walked = new List<int>();

        while (cursor.MoveNext())
        {
            walked.Add(cursor.Current[0].Number);
        }

        Assert.That(walked, Is.EqualTo(expected), "the walk starts on the third segment and visits every one after it");
    }

    /// <summary>
    /// The element walk of the read-only view is the write walk narrowed, so it reaches the entities a chunk holds now
    /// rather than the ones it held when the view was made.
    /// </summary>
    [Test]
    public void TheReadOnlyElements_VisitTheEntitiesEachChunkHoldsNow()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, 1024);

        for (var i = 0; i < 4; i++)
        {
            repository.Insert(new Value(i));
        }

        var elements = repository.Query(VALUE_FILTER).Segments<Value>().Elements;

        Assert.That(Seen(elements), Is.EqualTo(new List<int> { 0, 1, 2, 3 }), "the four entities are walked");

        for (var i = 4; i < 8; i++)
        {
            repository.Insert(new Value(i));
        }

        Assert.That(Seen(elements), Is.EqualTo(new List<int> { 0, 1, 2, 3, 4, 5, 6, 7 }), "the chunk grew, and the walk reaches what it holds now");

        static List<int> Seen(ReadOnlyChunkLayout.ReadOnlySegmentElements<Value> elements)
        {
            var seen = new List<int>();

            foreach (var element in elements)
            {
                seen.Add(element.Number);
            }

            return seen;
        }
    }
}