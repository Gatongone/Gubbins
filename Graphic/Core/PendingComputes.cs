namespace Gubbins.Graphic;

/// <summary>
/// The kernels of one device that have dispatches recorded and not yet executed, in the order they recorded them.
/// </summary>
/// <remarks>
/// <para>
/// A dispatch is recorded into the submission its backend is building rather than executed when the call is made, so
/// something has to submit them. The layer publishes the writes of a device at a synchronization point, and that is the
/// point every caller already has, so the kernels are kept here and submitted from there: a frame that records a dispatch
/// per system pays one wait rather than one per dispatch.
/// </para>
/// <para>
/// The order is the order the dispatches were recorded in, which is what makes a frame that runs one system over what
/// another wrote read the result it should: each kernel records into its own submission, so the layer has to hand them to
/// the device in the order the caller made the calls rather than in the order the kernels happened to be loaded.
/// </para>
/// </remarks>
internal sealed class PendingComputes
{
    private readonly List<GpuKernel> m_Order = new();

    /// <summary>
    /// Records that a kernel has dispatches waiting, which puts it after the ones that recorded before it.
    /// </summary>
    /// <param name="kernel">The kernel.</param>
    internal void Mark(GpuKernel kernel) => m_Order.Add(kernel);

    /// <summary>
    /// Forgets a kernel, which is what releasing one does.
    /// </summary>
    /// <param name="kernel">The kernel.</param>
    internal void Forget(GpuKernel kernel) => m_Order.Remove(kernel);

    /// <summary>
    /// Submits what every waiting kernel recorded, in the order it recorded it, and waits for all of it.
    /// </summary>
    /// <returns><see langword="true"/> when every kernel finished what it was given.</returns>
    internal bool Submit()
    {
        var submitted = true;

        for (var index = 0; index < m_Order.Count; index++)
        {
            if (!m_Order[index].Submit())
            {
                submitted = false;
            }
        }

        m_Order.Clear();
        return submitted;
    }
}
