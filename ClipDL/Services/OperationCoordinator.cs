namespace ClipDL.Services;

public sealed class OperationCoordinator
{
    private readonly object _gate = new();
    private OperationKind _active;

    public event EventHandler? StateChanged;
    public bool IsMediaOperationActive { get { lock (_gate) return _active == OperationKind.Media; } }
    public bool IsUpdateActive { get { lock (_gate) return _active == OperationKind.Update; } }

    public IDisposable? TryBeginMediaOperation() => TryBegin(OperationKind.Media);
    public IDisposable? TryBeginUpdate() => TryBegin(OperationKind.Update);

    private IDisposable? TryBegin(OperationKind kind)
    {
        lock (_gate)
        {
            if (_active != OperationKind.None) return null;
            _active = kind;
        }
        StateChanged?.Invoke(this, EventArgs.Empty);
        return new Lease(this);
    }

    private void Release()
    {
        lock (_gate) _active = OperationKind.None;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }

    private enum OperationKind { None, Media, Update }
    private sealed class Lease(OperationCoordinator owner) : IDisposable
    {
        private OperationCoordinator? _owner = owner;
        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Release();
    }
}
