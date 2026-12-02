namespace Gubbins.Entities.Tests;

/// <summary>
/// Covers the cached match a query reads: what makes it stale, and what shares it.
/// </summary>
[TestFixture]
public class QueryCacheTests
{
    private record struct Cached(int Value);

    private record struct Other(int Value);

    private static readonly ComponentFilter CACHED_FILTER = new ComponentFilter().Include<Cached>();

    /// <summary>
    /// A layout is counted when it is made, so it holds the chunks that existed then and a later one holds the new
    /// chunks: the count a loop reads and the segments it walks belong to the same moment.
    /// </summary>
    [Test]
    public void ALayout_CountsTheChunksItWasMadeFrom()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, 64);

        var before = repository.Command(CACHED_FILTER);

        Assert.That(before.SegmentCount, Is.Zero, "nothing has been inserted yet");

        for (var i = 0; i < 40; i++)
        {
            repository.Insert(new Cached(i));
        }

        Assert.That(before.SegmentCount, Is.Zero, "the layout holds the chunks it counted, so the inserts are not in it");
        Assert.That(repository.Command(CACHED_FILTER).SegmentCount, Is.GreaterThan(0), "a layout made after the inserts holds them");
    }

    /// <summary>
    /// A new layout sees the entities of a chunk that appeared after the match was taken, which is the invalidation a
    /// chunk the query had not seen has to cause.
    /// </summary>
    [Test]
    public void ANewLayout_SeesAChunkThatAppearedAfterThePreviousOne()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, 64);

        repository.Insert(new Cached(0));

        var before = repository.Command(CACHED_FILTER);

        Assert.That(before.SegmentCount, Is.EqualTo(1), "one chunk was matched");

        // Enough entities to fill the chunk and open another, without asking the query anything in between.
        for (var index = 1; index < 200; index++)
        {
            repository.Insert(new Cached(index));
        }

        var after = repository.Command(CACHED_FILTER);

        Assert.That(after.SegmentCount, Is.GreaterThan(1), "the chunks the inserts opened are matched by a new layout");
        Assert.That(after.ElementCount, Is.EqualTo(200), "every entity inserted is in the layout");
    }
    /// <summary>
    /// Two views of the same components share one cached match, even though the filters are different values holding
    /// different arrays: the filter is compared by what it names.
    /// </summary>
    [Test]
    public void TwoViews_OfTheSameFilter_ShareOneCachedMatch()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);

        var first = repository.Command(new ComponentFilter().Include<Cached>());
        var second = repository.Command(new ComponentFilter().Include<Cached>());

        Assert.That(second.Query, Is.SameAs(first.Query), "the filter is compared by the types it names");
    }

    /// <summary>
    /// Two filters that name different components do not share a cached match.
    /// </summary>
    [Test]
    public void TwoViews_OfDifferentFilters_DoNotShareACachedMatch()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);

        var first = repository.Command(new ComponentFilter().Include<Cached>());
        var second = repository.Command(new ComponentFilter().Include<Cached>(), 0);

        Assert.That(second.Query, Is.SameAs(first.Query), "a change filter narrows the same match rather than making a new one");

        var other = repository.Command(new ComponentFilter().Include<Cached>().Include<Other>());

        Assert.That(other.Query, Is.Not.SameAs(first.Query), "a different component set is a different match");
    }

    /// <summary>
    /// Taking the view with disabled entities included matches a different set, so it is cached apart from the one that
    /// skips them.
    /// </summary>
    [Test]
    public void AViewThatIncludesDisabled_IsCachedApart()
    {
        using var repository = new EntityRepository(TestAllocator.Shared);

        var skipping = repository.Command(CACHED_FILTER);
        var including = skipping.IncludeDisabled();

        Assert.That(including.Query, Is.Not.SameAs(skipping.Query), "the two views match different archetypes");
        Assert.That(including.Query.IncludeDisabled, Is.True);
    }

    /// <summary>
    /// The index of a segment resolves against the cached match, so it still names the chunk it did after the match was
    /// rebuilt by an insert.
    /// </summary>
    [Test]
    public void AReBuiltMatch_ResolvesTheSameSegmentsInTheSameOrder()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, 64);

        for (var i = 0; i < 10; i++)
        {
            repository.Insert(new Cached(i));
        }

        var view = repository.Command(CACHED_FILTER);

        Assert.That(view.SegmentCount, Is.GreaterThan(1), "the repository holds more than one chunk");

        var expected = new List<int>();

        foreach (var segment in view.Segments<Cached>())
        {
            expected.Add(segment[0].Value);
        }

        for (var i = 10; i < 30; i++)
        {
            repository.Insert(new Cached(i));
        }


        // The first segments still hold the entities they held before the inserts, in the same order.
        var actual = new List<int>();

        foreach (var segment in view.Segments<Cached>())
        {
            actual.Add(segment[0].Value);
        }

        Assert.That(actual, Is.EqualTo(expected), "the segments are the ones they were, in the same order");
    }
    /// <summary>
    /// A view counts the entities a chunk holds now rather than the ones it held when the view was made: a chunk is
    /// storage the view points at, so filling it with more entities is visible through the same view.
    /// </summary>
    [Test]
    public void AView_MadeBeforeAnInsert_CountsTheEntitiesTheChunkHoldsNow()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, 1024);

        for (var i = 0; i < 4; i++)
        {
            repository.Insert(new Cached(i));
        }

        var view = repository.Command(CACHED_FILTER);
        var segments = view.Segments<Cached>();

        Assert.That(segments.Count, Is.EqualTo(1), "the four entities are in one chunk");

        Assert.Multiple(() =>
        {
            Assert.That(segments.ElementCount, Is.EqualTo(4));
            Assert.That(view.SegmentCount, Is.EqualTo(1));
        });

        for (var i = 4; i < 8; i++)
        {
            repository.Insert(new Cached(i));
        }

        Assert.Multiple(() =>
        {
            Assert.That(segments.Count, Is.EqualTo(1), "no new chunk was opened, so the view holds the same segment");
            Assert.That(view.SegmentCount, Is.EqualTo(1), "the chunks the view was counted from did not change");
            Assert.That(segments.ElementCount, Is.EqualTo(8), "the chunk grew, and the view counts what it holds now");
        });

        var seen = new List<int>();

        foreach (var segment in segments)
        {
            for (var element = 0; element < segment.Length; element++)
            {
                seen.Add(segment[element].Value);
            }
        }

        Assert.That(seen, Is.EquivalentTo(new[] { 0, 1, 2, 3, 4, 5, 6, 7 }));
    }
}
