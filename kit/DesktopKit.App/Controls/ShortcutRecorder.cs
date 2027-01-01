using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Threading;
using DesktopKit.Core.Input;
using KeyModifiers = DesktopKit.Core.Input.KeyModifiers;
using DesktopKit.Presentation.Resources;

namespace DesktopKit.App.Controls;

/// <summary>
/// Shows a keyboard shortcut as key caps and records a new one: click it (or tab to it), then press the combination.
/// <see cref="IsRecording"/> is <see langword="true"/> while it listens; setting it to <see langword="false"/> ends
/// recording. Esc cancels, Tab moves on. Each combination is passed to <see cref="Command"/> as a <see cref="KeyCombination"/>.
/// </summary>
public sealed class ShortcutRecorder : TemplatedControl
{
    public static readonly StyledProperty<IReadOnlyList<string>?> KeysProperty =
        AvaloniaProperty.Register<ShortcutRecorder, IReadOnlyList<string>?>(nameof(Keys));

    public static readonly StyledProperty<ICommand?> CommandProperty =
        AvaloniaProperty.Register<ShortcutRecorder, ICommand?>(nameof(Command));

    public static readonly StyledProperty<bool> IsRecordingProperty =
        AvaloniaProperty.Register<ShortcutRecorder, bool>(nameof(IsRecording), defaultBindingMode: Avalonia.Data.BindingMode.TwoWay);

    static ShortcutRecorder()
    {
        FocusableProperty.OverrideDefaultValue<ShortcutRecorder>(true);
    }

    /// <summary>Labels of the current shortcut's keys, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string>? Keys
    {
        get => GetValue(KeysProperty);
        set => SetValue(KeysProperty, value);
    }

    public ICommand? Command
    {
        get => GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public bool IsRecording
    {
        get => GetValue(IsRecordingProperty);
        set => SetValue(IsRecordingProperty, value);
    }

    /// <summary>The shortcut as one text, e.g. Ctrl+Shift+V.</summary>
    internal string Shortcut => string.Join('+', Keys ?? []);

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus(NavigationMethod.Pointer);
        e.Handled = true;
    }

    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        SetCurrentValue(IsRecordingProperty, true);
    }

    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        SetCurrentValue(IsRecordingProperty, false);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Tab:
                base.OnKeyDown(e); // Keep keyboard navigation working.
                return;
            case Key.Escape:
                e.Handled = true;
                SetCurrentValue(IsRecordingProperty, false);
                return;
            case Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
                or Key.LWin or Key.RWin or Key.System:
                e.Handled = true;
                return; // Wait for the main key of the combination.
        }

        e.Handled = true;
        var combination = new KeyCombination(ToKeyModifiers(e.KeyModifiers), ToVirtualKey(e.Key));
        if (Command?.CanExecute(combination) == true)
        {
            Command.Execute(combination);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsRecordingProperty)
        {
            PseudoClasses.Set(":recording", change.GetNewValue<bool>());

            // Recording ends when the owner says so (e.g. a valid shortcut was set) or on Esc: give up the focus that started it.
            if (change.GetNewValue<bool>() is false && IsFocused)
            {
                _ = TopLevel.GetTopLevel(this)?.FocusManager?.Focus(null);
            }
        }
        else if (change.Property == KeysProperty && ControlAutomationPeer.FromElement(this) is Peer peer)
        {
            peer.RaiseValueChanged(string.Join('+', change.GetOldValue<IReadOnlyList<string>?>() ?? []));
        }
    }

    /// <summary>
    /// The Windows virtual key of the keys a hotkey can have (<see cref="Hotkey"/>); 0 for any other, which makes it an
    /// unsupported combination.
    /// </summary>
    internal static ushort ToVirtualKey(Key key) => key switch
    {
        >= Key.A and <= Key.Z => (ushort)('A' + (key - Key.A)),
        >= Key.D0 and <= Key.D9 => (ushort)('0' + (key - Key.D0)),
        >= Key.F1 and <= Key.F24 => (ushort)(0x70 + (key - Key.F1)),
        Key.Space => 0x20,
        Key.Insert => 0x2D,
        Key.Pause => 0x13,
        _ => 0,
    };

    private static KeyModifiers ToKeyModifiers(Avalonia.Input.KeyModifiers modifiers)
    {
        var result = KeyModifiers.None;
        if (modifiers.HasFlag(Avalonia.Input.KeyModifiers.Control))
        {
            result |= KeyModifiers.Control;
        }

        if (modifiers.HasFlag(Avalonia.Input.KeyModifiers.Alt))
        {
            result |= KeyModifiers.Alt;
        }

        if (modifiers.HasFlag(Avalonia.Input.KeyModifiers.Shift))
        {
            result |= KeyModifiers.Shift;
        }

        if (modifiers.HasFlag(Avalonia.Input.KeyModifiers.Meta))
        {
            result |= KeyModifiers.Windows;
        }

        return result;
    }

    /// <summary>Tells screen readers what the field is and which shortcut it holds, and lets them start recording.</summary>
    private sealed class Peer(ShortcutRecorder owner) : ControlAutomationPeer(owner), IValueProvider, IInvokeProvider
    {
        private ShortcutRecorder Recorder => (ShortcutRecorder)Owner;

        public string Value => Recorder.Shortcut;

        /// <summary>A shortcut is pressed, not written.</summary>
        public bool IsReadOnly => true;

        public void SetValue(string? value) => throw new InvalidOperationException("A shortcut is recorded from the keyboard.");

        public void Invoke()
        {
            if (!IsEnabled())
            {
                throw new ElementNotEnabledException();
            }

            // Answer first: recording moves the focus.
            Dispatcher.UIThread.Post(() => Recorder.Focus(NavigationMethod.Tab));
        }

        public void RaiseValueChanged(string old) => RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, old, Value);

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

        protected override string GetLocalizedControlTypeCore() => KitStrings.Hotkey_ControlType;

        protected override string GetClassNameCore() => nameof(ShortcutRecorder);
    }
}
