namespace Gubbins.Graphic;

/// <summary>
/// Work finished where the layer publishes what the device wrote, rather than by the call that recorded it.
/// </summary>
internal interface IPublishedWork
{
    /// <summary>Runs once everything recorded before the publication has executed and its writes are readable.</summary>
    void Published();
}