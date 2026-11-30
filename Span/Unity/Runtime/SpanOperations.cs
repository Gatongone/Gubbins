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
            // One implementation per type wins: the platform backend is inserted ahead of the built-in ones, which
            // stay registered behind it and answer wherever Burst is unavailable. Parallelism is no longer a
            // registration: a caller that owns a whole range splits it with ParallelRange and calls the operation on
            // each slice, so the Burst variants are the accelerated ones and the job variants are not registered.
            SpanOperations.RegisterSpanOperation(new BurstIntOperation(), front: true);
            SpanOperations.RegisterSpanOperation(new BurstUintOperation(), front: true);
            SpanOperations.RegisterSpanOperation(new BurstLongOperation(), front: true);
            SpanOperations.RegisterSpanOperation(new BurstUlongOperation(), front: true);
            SpanOperations.RegisterSpanOperation(new BurstFloatOperation(), front: true);
            SpanOperations.RegisterSpanOperation(new BurstDoubleOperation(), front: true);

            SpanOperations.RegisterSpanOperation(new BurstVector2Operation(), front: true);
            SpanOperations.RegisterSpanOperation(new BurstVector3Operation(), front: true);
            SpanOperations.RegisterSpanOperation(new BurstVector4Operation(), front: true);
        }
    }
}
