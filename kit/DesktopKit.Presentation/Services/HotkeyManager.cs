using DesktopKit.Core.Desktop;
using DesktopKit.Core.Input;
using DesktopKit.Presentation.Resources;

namespace DesktopKit.Presentation.Services;

/// <summary>
/// Keeps global hotkeys registered as their bindings ask, and says so when another program has one. While the user records
/// a new combination all are released, so pressing one records it instead of using it. Use from the UI thread.
/// </summary>
public sealed class HotkeyManager
{
    private readonly IGlobalHotkeys _hotkeys;
    private readonly StatusService _status;
    private readonly List<HotkeyBinding> _bindings = [];
    private int _suspensions;

    public HotkeyManager(IGlobalHotkeys hotkeys, StatusService status)
    {
        _hotkeys = hotkeys ?? throw new ArgumentNullException(nameof(hotkeys));
        _status = status ?? throw new ArgumentNullException(nameof(status));
    }

    internal bool IsSuspended => _suspensions > 0;

    /// <summary>A hotkey that runs <paramref name="pressed"/>. None is registered until the binding is given one.</summary>
    public HotkeyBinding Bind(Action pressed)
    {
        ArgumentNullException.ThrowIfNull(pressed);
        var binding = new HotkeyBinding(this, pressed);
        _bindings.Add(binding);
        return binding;
    }

    /// <summary>Releases every hotkey until the returned object is disposed.</summary>
    public IDisposable Suspend()
    {
        _suspensions++;
        ApplyAll();
        return new Suspension(this);
    }

    internal IDisposable? Register(Hotkey hotkey, Action pressed)
    {
        var registration = _hotkeys.Register(hotkey, pressed);
        if (registration is null)
        {
            _status.Report(KitStrings.Status_HotkeyUnavailable.Format(hotkey));
        }

        return registration;
    }

    private void Resume()
    {
        _suspensions--;
        ApplyAll();
    }

    private void ApplyAll() => _bindings.ForEach(binding => binding.Apply());

    private sealed class Suspension(HotkeyManager owner) : IDisposable
    {
        private HotkeyManager? _owner = owner;

        public void Dispose() => Interlocked.Exchange(ref _owner, null)?.Resume();
    }
}

/// <summary>One global hotkey: which keys it should have now, and what it does.</summary>
public sealed class HotkeyBinding
{
    private readonly HotkeyManager _manager;
    private readonly Action _pressed;
    private Hotkey? _requested;
    private IDisposable? _registration;

    internal HotkeyBinding(HotkeyManager manager, Action pressed)
    {
        _manager = manager;
        _pressed = pressed;
    }

    /// <summary>Raised after <see cref="Registered"/> changes.</summary>
    public event EventHandler? RegisteredChanged;

    /// <summary>The keys it should have; <see langword="null"/> for none, which leaves them to other programs.</summary>
    public Hotkey? Hotkey
    {
        get;
        set
        {
            field = value;
            Apply();
        }
    }

    /// <summary>The keys that work now; <see langword="null"/> while it has none, is suspended, or was refused.</summary>
    public Hotkey? Registered => _registration is null ? null : _requested;

    /// <summary>
    /// Registers and releases whatever differs from what should be registered now. Asking for the same hotkey again does
    /// nothing: it is registered already, or was refused, which a retry would not change.
    /// </summary>
    internal void Apply()
    {
        var wanted = _manager.IsSuspended ? null : Hotkey;
        if (wanted == _requested)
        {
            return;
        }

        var before = Registered;
        _registration?.Dispose();
        _requested = wanted;
        _registration = wanted is { } hotkey ? _manager.Register(hotkey, _pressed) : null;
        if (Registered != before)
        {
            RegisteredChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
