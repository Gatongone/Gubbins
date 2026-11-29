using Unity.Burst;

namespace Gubbins.Span
{
    /// <summary>
    /// Burst-compiled job-scheduled long integer span operation.
    /// </summary>
    internal class BurstJobIntOperation : JobIntOperation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }

    /// <summary>
    /// Burst-compiled job-scheduled unsigned integer span operation.
    /// </summary>
    internal class BurstJobUintOperation : JobUintOperation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }

    /// <summary>
    /// Burst-compiled job-scheduled long integer span operation.
    /// </summary>
    internal class BurstJobLongOperation : JobLongOperation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }

    /// <summary>
    /// Burst-compiled job-scheduled unsigned long integer span operation.
    /// </summary>
    internal class BurstJobUlongOperation : JobUlongOperation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }

    /// <summary>
    /// Burst-compiled job-scheduled floating-point span operation.
    /// </summary>
    internal class BurstJobFloatOperation : JobFloatOperation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }

    /// <summary>
    /// Burst-compiled job-scheduled double-precision floating-point span operation.
    /// </summary>
    internal class BurstJobDoubleOperation : JobDoubleOperation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }

    /// <summary>
    /// Burst-compiled job-scheduled Vector2 span operation.
    /// </summary>
    internal class BurstJobVector2Operation : JobVector2Operation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }

    /// <summary>
    /// Burst-compiled job-scheduled Vector3 span operation.
    /// </summary>
    internal class BurstJobVector3Operation : JobVector3Operation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }

    /// <summary>
    /// Burst-compiled job-scheduled Vector4 span operation.
    /// </summary>
    internal class BurstJobVector4Operation : JobVector4Operation
    {
        public override bool Supported => base.Supported && BurstCompiler.IsEnabled;
    }
}