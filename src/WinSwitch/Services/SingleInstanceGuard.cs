using System.Threading;

namespace WinSwitch.Services;

/// <summary>Enforces a single running instance via a named global mutex.</summary>
public sealed class SingleInstanceGuard : IDisposable
{
    private const string MutexName = @"Global\WinSwitch-SingleInstance-3f2a8c1e-7b4d-4e9a-9f01-2c5e7a8d1b6f";
    private Mutex? _mutex;

    public bool IsFirstInstance { get; private set; }

    public bool TryAcquire()
    {
        _mutex = new Mutex(initiallyOwned: true, name: MutexName, createdNew: out bool createdNew);
        IsFirstInstance = createdNew;
        if (!createdNew)
        {
            // Another instance owns it; release our handle.
            try { _mutex.ReleaseMutex(); } catch { }
            _mutex.Dispose();
            _mutex = null;
        }
        return createdNew;
    }

    public void Dispose()
    {
        if (_mutex != null)
        {
            try { _mutex.ReleaseMutex(); } catch { }
            _mutex.Dispose();
            _mutex = null;
        }
    }
}
