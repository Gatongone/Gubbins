using System.Numerics;
using Gubbins.Span;

namespace Gubbins.Entities.Tests;

[TestFixture]
public sealed class ComponentsParallelTests
{
    private const int CHUNK_SIZE = 256;
    private const int ENTITY_COUNT = 1_000;
    private static readonly ComponentFilter filter = new ComponentFilter().Include<int>();

    private static EntityRepository CreateRepository()
    {
        var repository = new EntityRepository(TestAllocator.Shared, CHUNK_SIZE);
        for (var i = 0; i < ENTITY_COUNT; i++)
        {
            repository.Insert(1, 1.2f);
        }

        return repository;
    }

    private static EntityRepository CreateRepository<T>(T value) where T : unmanaged
    {
        var repository = new EntityRepository(TestAllocator.Shared, CHUNK_SIZE);
        for (var i = 0; i < ENTITY_COUNT; i++)
        {
            repository.Insert(value);
        }

        return repository;
    }

    private static void AssertAllValues(EntityRepository repository, int expected)
    {
        var chunks = repository.Command(filter);
        using var components = chunks.GetLayout<int>();
        var elements = components.Elements;

        Assert.That(elements.Count, Is.EqualTo(ENTITY_COUNT));
        for (var i = 0; i < elements.Count; i++)
        {
            Assert.That(elements[i], Is.EqualTo(expected));
        }
    }

    [Test]
    public void Add_ShouldAddOperand()
    {
        using var repository = CreateRepository();

        var chunks = repository.Command(filter);
        using (var components = chunks.GetLayout<int>())
        {
            components.Add(2);
        }

        AssertAllValues(repository, 3);
    }

    [Test]
    public void ApplyParallel_ShouldSupportTheNumberOperationEnum()
    {
        using var repository = CreateRepository();

        var chunks = repository.Command(filter);
        using (var components = chunks.GetLayout<int>())
        {
            components.ApplyParallel(NumberOperation.Multiply, 3);
            components.ApplyParallel(NumberOperation.Subtract, 1);
            components.ApplyParallel(NumberOperation.Modulo, 2);
        }

        // (1 * 3 - 1) % 2 = 0
        AssertAllValues(repository, 0);
    }

    [Test]
    public void ApplyParallel_ShouldSupportEveryNumberOperation()
    {
        using var repository = CreateRepository();

        var chunks = repository.Command(filter);
        using (var components = chunks.GetLayout<int>())
        {
            components.ApplyParallel(NumberOperation.Add, 4);       // 5
            components.ApplyParallel(NumberOperation.Multiply, 4);  // 20
            components.ApplyParallel(NumberOperation.Subtract, 11); // 9
            components.ApplyParallel(NumberOperation.Divide, 3);    // 3
            components.ApplyParallel(NumberOperation.Modulo, 2);    // 1
        }

        AssertAllValues(repository, 1);
    }

    [Test]
    public void NamedOperationMethods_ShouldApplyEveryOperation()
    {
        using var repository = CreateRepository();

        var chunks = repository.Command(filter);
        using (var components = chunks.GetLayout<int>())
        {
            components.Add(4);       // 5
            components.Multiply(4);  // 20
            components.Subtract(11); // 9
            components.Divide(3);    // 3
            components.Modulo(2);    // 1
        }

        AssertAllValues(repository, 1);
    }

    [Test]
    public void ApplyParallel_ShouldSupportNonAddOperations()
    {
        using var repository = CreateRepository();
        var operation = SpanOperations.GetOperation<int, ISpanNumberOperation<int>>()!;

        var chunks = repository.Command(filter);
        using (var components = chunks.GetLayout<int>())
        {
            components.ApplyParallel(
                (Operation: operation, Operand: 3),
                static (Span<int> span, (ISpanNumberOperation<int> Operation, int Operand) state) =>
                    state.Operation.Multiply(span, state.Operand, span));
        }

        AssertAllValues(repository, 3);
    }

    [Test]
    public void ApplyReal_ShouldApplySqrtInPlace()
    {
        using var repository = CreateRepository(4f);

        var chunks = repository.Command(new ComponentFilter().Include<float>());
        using (var components = chunks.GetLayout<float>())
        {
            components.ApplyReal(0, static (operation, span, _) => operation.Sqrt(span, span));

            var elements = components.Elements;
            for (var i = 0; i < elements.Count; i++)
            {
                Assert.That(elements[i], Is.EqualTo(2f).Within(1e-6f));
            }
        }
    }

    [Test]
    public void ApplyReal_ShouldPassScalarParametersThroughState()
    {
        using var repository = CreateRepository(3f);

        var chunks = repository.Command(new ComponentFilter().Include<float>());
        using (var components = chunks.GetLayout<float>())
        {
            components.ApplyReal(
                (Min: 1f, Max: 2f),
                static (operation, span, range) => operation.Clamp(span, range.Min, range.Max, span));

            var elements = components.Elements;
            for (var i = 0; i < elements.Count; i++)
            {
                Assert.That(elements[i], Is.EqualTo(2f));
            }
        }
    }

    [Test]
    public void ApplyVector_ShouldNormalizeInPlace()
    {
        using var repository = CreateRepository(new Vector2(3f, 4f));

        var chunks = repository.Command(new ComponentFilter().Include<Vector2>());
        using (var components = chunks.GetLayout<Vector2>())
        {
            components.ApplyVector(
                Vector2.Zero,
                static (operation, span, _) => operation.Normalize(span, span));

            var elements = components.Elements;
            for (var i = 0; i < elements.Count; i++)
            {
                Assert.That(elements[i].X, Is.EqualTo(0.6f).Within(1e-6f));
                Assert.That(elements[i].Y, Is.EqualTo(0.8f).Within(1e-6f));
            }
        }
    }

    [Test]
    public void ApplyShift_ShouldShiftEveryElement()
    {
        using var repository = CreateRepository(1);

        var chunks = repository.Command(filter);
        using (var components = chunks.GetLayout<int>())
        {
            components.ApplyShift(3, static (operation, span, count) => operation.ShiftLeft(span, count, span));
        }

        AssertAllValues(repository, 8);
    }

    [Test]
    public void ApplyNumber_ShouldReachOperationsMissingFromTheEnum()
    {
        using var repository = CreateRepository();

        var chunks = repository.Command(filter);
        using (var components = chunks.GetLayout<int>())
        {
            components.ApplyNumber(
                5,
                static (operation, span, operand) => operation.Multiply(span, operand, span));
        }

        AssertAllValues(repository, 5);
    }
}