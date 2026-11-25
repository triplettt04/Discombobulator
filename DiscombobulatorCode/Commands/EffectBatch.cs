namespace Discombobulator.DiscombobulatorCode.Commands;

/// <summary>
/// Groups effects that are made one at a time but count as one, like giving Mushrooms to ALL enemies (one Apply per
/// enemy) or Transferring from ALL Attacks (one Transfer per card). A "the first time" bonus can remember the batch it
/// was first used in and keep applying for the rest of that batch.
/// Nested batches join the outer one. It only depends on the commands run, so it stays in sync in multiplayer.
/// </summary>
public sealed class EffectBatch
{
    private int _nextId;

    /// <summary> The batch being run, or null outside one. </summary>
    public int? Current { get; private set; }

    public IDisposable Begin()
    {
        if (Current != null)
            return NoScope.Instance;

        Current = ++_nextId;
        return new Scope(this);
    }

    private sealed class Scope(EffectBatch batch) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            batch.Current = null;
        }
    }

    private sealed class NoScope : IDisposable
    {
        public static readonly NoScope Instance = new();
        public void Dispose() { }
    }
}