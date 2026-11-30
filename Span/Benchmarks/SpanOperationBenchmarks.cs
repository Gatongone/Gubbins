using System.Runtime.InteropServices;
using BenchmarkDotNet.Attributes;
using Gubbins.Span;

namespace Gubbins.Span.Benchmarks;

[MemoryDiagnoser]
[Orderer(BenchmarkDotNet.Order.SummaryOrderPolicy.FastestToSlowest)]
public class SpanOperationBenchmarks
{
    /// <summary>
    /// Span length in elements. The smallest value is above the vector width; the largest is large enough for memory
    /// bandwidth and scheduling costs to be amortized.
    /// </summary>
    [Params(16_384, 4_194_304)]
    public int Length { get; set; }

    private int[] m_Source = null!;
    private int[] m_Destination = null!;

    private readonly SerialNumberOperation<int> m_Scalar = new();
    private readonly SimdNumberOperation<int> m_Vector = new();

    [GlobalSetup]
    public void Setup()
    {
        m_Source = new int[Length];
        m_Destination = new int[Length];
        for (var i = 0; i < Length; i++)
        {
            m_Source[i] = i;
        }
    }

    [Benchmark(Baseline = true)]
    public void Scalar() => m_Scalar.Add(m_Source, 1, m_Destination);

    [Benchmark]
    public void Vector() => m_Vector.Add(m_Source, 1, m_Destination);

    /// <summary>
    /// The same vector body, split across the worker pool by the caller. This is what the removed parallel
    /// registration used to hide: partitioning is the caller's job, and this measures what it costs.
    /// </summary>
    [Benchmark]
    public void VectorPartitioned() => ParallelRange.For(
        Length,
        (Operation: m_Vector, Source: m_Source, Destination: m_Destination),
        static (start, length, state) => state.Operation.Add(
            state.Source.AsSpan(start, length),
            1,
            state.Destination.AsSpan(start, length)));
}
