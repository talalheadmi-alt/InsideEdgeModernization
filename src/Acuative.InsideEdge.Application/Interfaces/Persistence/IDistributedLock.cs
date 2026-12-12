namespace Acuative.InsideEdge.Application.Interfaces.Persistence;

/// <summary>
/// A named lock shared by every process that uses the same database, so that two copies of a service never run the same
/// work at once.
/// </summary>
public interface IDistributedLock
{
    /// <summary>
    /// Takes the lock without waiting. Returns the held lock, which is released when it is disposed, or null when another
    /// holder has it.
    /// </summary>
    Task<IAsyncDisposable?> TryAcquireAsync(string name, CancellationToken ct = default);
}
