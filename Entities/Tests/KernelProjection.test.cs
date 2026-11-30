using Gubbins.Span;

namespace Gubbins.Entities.Tests;

/// <summary>
/// A velocity component used by the kernel projection tests.
/// </summary>
public struct KernelVelocity
{
    /// <summary>The velocity along one axis.</summary>
    public float Value;
}

/// <summary>
/// A position component used by the kernel projection tests.
/// </summary>
public struct KernelPosition
{
    /// <summary>The position along one axis.</summary>
    public float Value;
}

/// <summary>
/// Kernels declared the way a game declares them, plus the entity projection the generator emits beside each one.
/// </summary>
public static partial class KernelSystems
{
    /// <summary>
    /// The sum observed by <see cref="Observe"/>. This field exists only so the read-only projection has something to
    /// prove it ran; a device-portable kernel would not touch static state.
    /// </summary>
    public static float Observed;

    /// <summary>
    /// Reads one column and writes another.
    /// </summary>
    /// <param name="i">The element index.</param>
    /// <param name="velocity">The column read.</param>
    /// <param name="position">The column written.</param>
    /// <param name="delta">The scale applied to every element.</param>
    [Pass]
    public static void Integrate(int i, ReadOnlySpan<KernelVelocity> velocity, Span<KernelPosition> position, float delta)
    {
        position[i] = new KernelPosition { Value = position[i].Value + velocity[i].Value * delta };
    }

    /// <summary>
    /// Reads one column and writes nothing, so its projection asks for the read side of the repository.
    /// </summary>
    /// <param name="i">The element index.</param>
    /// <param name="velocity">The column read.</param>
    [Pass]
    public static void Observe(int i, ReadOnlySpan<KernelVelocity> velocity)
    {
        Observed += velocity[i].Value;
    }

    /// <summary>
    /// Scales a column of one element type, which is the body the entity projection can run a vector at a time.
    /// </summary>
    /// <param name="i">The element index.</param>
    /// <param name="value">The column written in place.</param>
    /// <param name="factor">The scale applied to every element.</param>
    [Pass]
    public static void Drift(int i, Span<float> value, float factor)
    {
        value[i] *= factor;
    }

    /// <summary>
    /// Writes one field of a component in place, which is the shape a parallel projection has to accept as a write to
    /// the column rather than to something shared.
    /// </summary>
    /// <param name="i">The element index.</param>
    /// <param name="position">The column written in place.</param>
    /// <param name="step">The distance every element advances by.</param>
    [Pass]
    public static void Shift(int i, Span<KernelPosition> position, float step)
    {
        position[i].Value += step;
    }
}

/// <summary>
/// Exercises the entity projection of a kernel: the overload whose iteration space is the matched entities.
/// </summary>
[TestFixture]
public sealed class KernelEntityProjectionTests
{
    private const int CHUNK_SIZE = 256;
    private const int ENTITY_COUNT = 1_000;

    private static EntityRepository CreateRepository()
    {
        var repository = new EntityRepository(TestAllocator.Shared, CHUNK_SIZE);
        for (var i = 0; i < ENTITY_COUNT; i++)
        {
            repository.Insert(new KernelVelocity { Value = 2f }, new KernelPosition { Value = 10f });
        }

        return repository;
    }

    /// <summary>
    /// The projection derives the component set from the signature and runs the kernel over every matched entity.
    /// </summary>
    [Test]
    public void EntityProjection_ShouldRunOverEveryMatchingEntity()
    {
        using var repository = CreateRepository();

        KernelSystems.Integrate(repository, 3f);

        var chunks = repository.Command(new ComponentFilter().Include<KernelPosition>());
        var positions = chunks.Segments<KernelPosition>();
        var elements = positions.Elements;

        Assert.That(elements.Count, Is.EqualTo(ENTITY_COUNT));
        for (var i = 0; i < elements.Count; i++)
        {
            Assert.That(elements[i].Value, Is.EqualTo(16f));
        }
    }

    /// <summary>
    /// Only the entities that carry both declared columns are visited, which is what the generated filter encodes.
    /// </summary>
    [Test]
    public void EntityProjection_ShouldSkipEntitiesWithoutEveryColumn()
    {
        using var repository = new EntityRepository(TestAllocator.Shared, CHUNK_SIZE);
        for (var i = 0; i < 10; i++)
        {
            repository.Insert(new KernelVelocity { Value = 2f }, new KernelPosition { Value = 10f });
        }

        for (var i = 0; i < 90; i++)
        {
            // A position with no velocity: the kernel declares both, so these entities are not matched.
            repository.Insert(new KernelPosition { Value = 10f });
        }

        KernelSystems.Integrate(repository, 1f);

        var chunks = repository.Command(new ComponentFilter().Include<KernelPosition>());
        var positions = chunks.Segments<KernelPosition>();
        var elements = positions.Elements;

        Assert.That(elements.Count, Is.EqualTo(100));

        var advanced = 0;
        var untouched = 0;
        for (var i = 0; i < elements.Count; i++)
        {
            if (elements[i].Value == 12f)
            {
                advanced++;
            }
            else if (elements[i].Value == 10f)
            {
                untouched++;
            }
        }

        Assert.That(advanced, Is.EqualTo(10));
        Assert.That(untouched, Is.EqualTo(90));
    }

    /// <summary>
    /// A kernel that only reads asks for the read side of the repository, so the query interface is enough to call it.
    /// </summary>
    [Test]
    public void EntityProjection_ShouldTakeTheQueryInterfaceWhenNothingIsWritten()
    {
        using var repository = CreateRepository();
        KernelSystems.Observed = 0f;

        IEntityQuery query = repository;
        KernelSystems.Observe(query);

        Assert.That(KernelSystems.Observed, Is.EqualTo(ENTITY_COUNT * 2f));
    }

    /// <summary>
    /// A column of one element type over a range long enough to fill whole vectors and leave a remainder still lands
    /// on the value the kernel computes.
    /// </summary>
    [Test]
    public void EntityProjection_ShouldRunAVectorAtATime()
    {
        const int COUNT = 1_001;

        using var repository = new EntityRepository(TestAllocator.Shared, CHUNK_SIZE);
        for (var i = 0; i < COUNT; i++)
        {
            repository.Insert(2f);
        }

        KernelSystems.Drift(repository, 2.5f);

        var chunks = repository.Command(new ComponentFilter().Include<float>());
        var values = chunks.Segments<float>();
        var elements = values.Elements;

        Assert.That(elements.Count, Is.EqualTo(COUNT));
        for (var i = 0; i < elements.Count; i++)
        {
            Assert.That(elements[i], Is.EqualTo(5f));
        }
    }

    /// <summary>
    /// A world long enough to be worth a wake-up runs a pure kernel over segments on the worker pool, and every
    /// entity is still advanced exactly once.
    /// </summary>
    [Test]
    public void EntityProjection_ShouldChunkALongWorld()
    {
        const int COUNT = 300_000;

        using var repository = new EntityRepository(TestAllocator.Shared, CHUNK_SIZE);
        for (var i = 0; i < COUNT; i++)
        {
            repository.Insert(new KernelVelocity { Value = 2f }, new KernelPosition { Value = 10f });
        }

        KernelSystems.Integrate(repository, 3f);

        var chunks = repository.Command(new ComponentFilter().Include<KernelPosition>());
        var positions = chunks.Segments<KernelPosition>();
        var elements = positions.Elements;

        Assert.That(elements.Count, Is.EqualTo(COUNT));

        var expected = 0;
        var untouched = 0;
        for (var i = 0; i < elements.Count; i++)
        {
            if (elements[i].Value == 16f)
            {
                expected++;
            }
            else
            {
                untouched++;
            }
        }

        Assert.That(expected, Is.EqualTo(COUNT), "every entity is advanced exactly once");
        Assert.That(untouched, Is.Zero);
    }

    /// <summary>
    /// A body that writes a field of the component writes the column, so it earns the same chunked projection: every
    /// entity of a long world is advanced exactly once.
    /// </summary>
    [Test]
    public void EntityProjection_ShouldChunkAFieldWrite()
    {
        const int COUNT = 300_000;
        const float STEP = 2.5f;

        using var repository = new EntityRepository(TestAllocator.Shared, CHUNK_SIZE);
        for (var i = 0; i < COUNT; i++)
        {
            repository.Insert(new KernelPosition { Value = 10f });
        }

        KernelSystems.Shift(repository, STEP);

        var chunks = repository.Command(new ComponentFilter().Include<KernelPosition>());
        var elements = chunks.Segments<KernelPosition>().Elements;

        var total = 0f;
        foreach (ref readonly var position in elements)
        {
            total += position.Value;
        }

        Assert.That(elements.Count, Is.EqualTo(COUNT));
        Assert.That(total, Is.EqualTo(COUNT * (10f + STEP)), "every entity is advanced exactly once");
    }
}