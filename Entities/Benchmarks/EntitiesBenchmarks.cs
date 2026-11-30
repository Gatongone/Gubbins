using BenchmarkDotNet.Attributes;
using Gubbins.Async;
using Gubbins.Entities;
using Gubbins.Span;
using Gubbins.Unsafe;

namespace Gubbins.Entities.Benchmarks;

[MemoryDiagnoser]
[MaxIterationCount(25)]
public class EntitiesForeachBenchmarks
{
    private AllocatorHandle m_Handle;
    private EntityRepository m_Repository;
    private static readonly ComponentFilter s_Filter = new ComponentFilter().Include<int>();

    [Params(16 * 1024, 256 * 1024, 1024 * 1024, 4 * 1024 * 1024)]
    public int ChunkSize { get; set; }

    [GlobalSetup]
    public void Init()
    {
        m_Handle = AllocatorHandle.Create(new ArenaAllocator(ManagedAllocator.Global));
        m_Repository = new EntityRepository(m_Handle.Allocator, ChunkSize);
        var allocator = m_Handle.Allocator;
        allocator.Alloc<int>(1000000, 8);
        allocator.Reset();
        for (var i = 0; i < 1024 * 100; i++)
        {
            m_Repository.Insert(1, 1.2f);
            m_Repository.Insert('a', 1, 1.2f);
            m_Repository.Insert(DateTime.Now, 1, 1.2f);
        }
    }

    [GlobalCleanup]
    public void Cleanup() => m_Handle.Dispose();

    [Benchmark(Baseline = true)]
    public void Foreach()
    {
        var chunks = m_Repository.Command(s_Filter);
        chunks.ForEach(static (in Entity _, ref int a) => { a += 1; });
    }

    [Benchmark]
    public async Asynchronous ForeachAsync()
    {
        var chunks = m_Repository.Command(s_Filter);
        await chunks.ForEachAsync(static (in Entity _, ref int a) => { a += 1; });
    }

    [Benchmark]
    public void ForeachElementsWithForEach()
    {
        var chunks = m_Repository.Command(s_Filter);
        using var num = chunks.GetLayout<int>();
        var elements = num.Elements;
        foreach (ref var element in elements)
        {
            element += 1;
        }
    }

    private static readonly SerialNumberOperation<int> s_Scalar = new();

    private static readonly SimdNumberOperation<int> s_Vector = new();

    [Benchmark]
    public void ForeachSegmentsSpanWithScalar()
    {
        var chunks = m_Repository.Command(s_Filter);
        using var num = chunks.GetLayout<int>();
        var segments = num.Segments;
        for (var i = 0; i < segments.Count; i++)
        {
            var span = segments[i];
            s_Scalar.Add(span, 1, span);
        }
    }

    [Benchmark]
    public void ForeachSegmentsSpanWithVector()
    {
        var chunks = m_Repository.Command(s_Filter);
        using var num = chunks.GetLayout<int>();
        var segments = num.Segments;
        for (var i = 0; i < segments.Count; i++)
        {
            var span = segments[i];
            s_Vector.Add(span, 1, span);
        }
    }

    [Benchmark]
    public void ForeachSegmentsSpanWithChunkedOperation()
    {
        var chunks = m_Repository.Command(s_Filter);
        using var num = chunks.GetLayout<int>();
        num.Add(1);
    }
}