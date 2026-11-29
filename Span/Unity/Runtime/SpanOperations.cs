namespace Gubbins.Span
{
    internal static class SpanOperationsRegistration
    {
#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
#else
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterAssembliesLoaded)]
#endif
        private static void RegisterDefaultOperation()
        {
            // front: true lets the platform backend win over the built-in implementations while those stay
            // registered behind it as fallbacks when Burst or the job worker pool is unavailable.
            SpanOperations.RegisterSpanOperation(new BurstIntOperation(), IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstUintOperation(), IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstLongOperation(), IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstUlongOperation(), IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstFloatOperation(), IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstDoubleOperation(), IterationMode.Simd, front: true);

            SpanOperations.RegisterSpanOperation(new JobIntOperation(), IterationMode.Parallel, front: true);
            SpanOperations.RegisterSpanOperation(new JobUintOperation(), IterationMode.Parallel, front: true);
            SpanOperations.RegisterSpanOperation(new JobLongOperation(), IterationMode.Parallel, front: true);
            SpanOperations.RegisterSpanOperation(new JobUlongOperation(), IterationMode.Parallel, front: true);
            SpanOperations.RegisterSpanOperation(new JobFloatOperation(), IterationMode.Parallel, front: true);
            SpanOperations.RegisterSpanOperation(new JobDoubleOperation(), IterationMode.Parallel, front: true);

            SpanOperations.RegisterSpanOperation(new BurstJobIntOperation(), IterationMode.Parallel | IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstJobUintOperation(), IterationMode.Parallel | IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstJobLongOperation(), IterationMode.Parallel | IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstJobUlongOperation(), IterationMode.Parallel | IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstJobFloatOperation(), IterationMode.Parallel | IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstJobDoubleOperation(), IterationMode.Parallel | IterationMode.Simd, front: true);

            SpanOperations.RegisterSpanOperation(new BurstVector2Operation(), IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstVector3Operation(), IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstVector4Operation(), IterationMode.Simd, front: true);

            SpanOperations.RegisterSpanOperation(new JobVector2Operation(), IterationMode.Parallel, front: true);
            SpanOperations.RegisterSpanOperation(new JobVector3Operation(), IterationMode.Parallel, front: true);
            SpanOperations.RegisterSpanOperation(new JobVector4Operation(), IterationMode.Parallel, front: true);

            SpanOperations.RegisterSpanOperation(new BurstJobVector2Operation(), IterationMode.Parallel | IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstJobVector3Operation(), IterationMode.Parallel | IterationMode.Simd, front: true);
            SpanOperations.RegisterSpanOperation(new BurstJobVector4Operation(), IterationMode.Parallel | IterationMode.Simd, front: true);
        }
    }
}
