namespace Gubbins.Graphic;

/// <summary>
/// The kernels loaded on one device that have dispatches recorded and not yet executed.
/// </summary>
/// <remarks>
/// <para>
/// A dispatch is recorded into the submission its backend is building rather than executed when the call is made, so
/// something has to submit them. The layer publishes the writes of a device at a synchronization point, and that is the
/// point every caller already has, so the kernels are kept here and submitted from there: a frame that records a dispatch
/// per system pays one wait rather than one per dispatch.
/// </para>
/// <para>
/// The kernels are the ones this layer loaded on the device, which is why the type lives beside the device rather than
/// beside a kernel: a level, a test and a benchmark that each loaded a kernel all publish through the same device.
/// </para>
/// </remarks>
internal sealed class PendingComputes
{
    private readonly List<GpuKernel> m_Kernels = new();

    /// <summary>
    /// Starts tracking a kernel, which the caller removes when it is released.
    /// </summary>
    /// <param name="kernel">The kernel.</param>
    internal void Add(GpuKernel kernel) => m_Kernels.Add(kernel);

    /// <summary>
    /// Stops tracking a kernel, which is what releasing one does.
    /// </summary>
    /// <param name="kernel">The kernel.</param>
    internal void Remove(GpuKernel kernel) => m_Kernels.Remove(kernel);

    /// <summary>
    /// Submits what every tracked kernel recorded and waits for it.
    /// </summary>
    /// <returns><see langword="true"/> when every kernel finished what it was given.</returns>
    internal bool Submit()
    {
        foreach (var kernel in m_Kernels)
        {
            if (!kernel.Submit())
            {
                return false;
            }
        }

        return true;
    }
}
