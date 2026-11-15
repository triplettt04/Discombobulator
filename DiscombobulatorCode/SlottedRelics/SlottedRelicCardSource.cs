namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

/// <summary> The current siphoning slotted relic, so cards it generates can be animated out of its orb. </summary>
public static class SlottedRelicCardSource
{
    public static DiscombobulatorSlottedRelic? Current { get; private set; }

    public static IDisposable Begin(DiscombobulatorSlottedRelic relic)
    {
        var previous = Current;
        Current = relic;
        return new Scope(previous);
    }

    private sealed class Scope(DiscombobulatorSlottedRelic? previous) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            Current = previous;
        }
    }
}