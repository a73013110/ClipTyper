using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Input;
using DesktopKit.Core.Input;
using DesktopKit.Presentation.Resources;

namespace DesktopKit.App.Controls;

/// <summary>
/// Shows a keyboard shortcut as key caps and records a new one: click it (or tab to it), then press the combination.
/// <see cref="IsRecording"/> is <see langword="true"/> while it listens; setting it to <see langword="false"/> ends
/// recording. Esc cancels, Tab moves on. Each combination is passed to <see cref="Command"/> as a <see cref="KeyCombination"/>.
/// </summary>
public sealed class ShortcutRecorder : Control
{
    public static readonly DependencyProperty KeysProperty =
        DependencyProperty.Register(nameof(Keys), typeof(IReadOnlyList<string>), typeof(ShortcutRecorder), new FrameworkPropertyMetadata(null, OnKeysChanged));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(ShortcutRecorder), new FrameworkPropertyMetadata(null));

    public static readonly DependencyProperty IsRecordingProperty =
        DependencyProperty.Register(
            nameof(IsRecording),
            typeof(bool),
            typeof(ShortcutRecorder),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsRecordingChanged));

    static ShortcutRecorder()
    {
        FocusableProperty.OverrideMetadata(typeof(ShortcutRecorder), new FrameworkPropertyMetadata(true));
    }

    /// <summary>Labels of the current shortcut's keys, e.g. Ctrl, Shift, V.</summary>
    public IReadOnlyList<string>? Keys
    {
        get => (IReadOnlyList<string>?)GetValue(KeysProperty);
        set => SetValue(KeysProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public bool IsRecording
    {
        get => (bool)GetValue(IsRecordingProperty);
        set => SetValue(IsRecordingProperty, value);
    }

    /// <summary>The shortcut as one text, e.g. Ctrl+Shift+V.</summary>
    private string Shortcut => string.Join('+', Keys ?? []);

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        Focus();
        e.Handled = true;
    }

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        SetCurrentValue(IsRecordingProperty, true);
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        SetCurrentValue(IsRecordingProperty, false);
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        var key = e.Key switch
        {
            Key.System => e.SystemKey,
            Key.ImeProcessed => e.ImeProcessedKey,
            Key.DeadCharProcessed => e.DeadCharProcessedKey,
            _ => e.Key,
        };

        switch (key)
        {
            case Key.Tab:
                return; // Keep keyboard navigation working.
            case Key.Escape:
                e.Handled = true;
                SetCurrentValue(IsRecordingProperty, false);
                return;
            case Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
                or Key.LWin or Key.RWin:
                e.Handled = true;
                return; // Wait for the main key of the combination.
        }

        e.Handled = true;
        var combination = new KeyCombination(ToKeyModifiers(Keyboard.Modifiers), (ushort)KeyInterop.VirtualKeyFromKey(key));
        if (Command?.CanExecute(combination) == true)
        {
            Command.Execute(combination);
        }
    }

    private static void OnIsRecordingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        // Recording ends when the owner says so (e.g. a valid shortcut was set) or on Esc: give up the focus that started it.
        if (e.NewValue is false && d is ShortcutRecorder { IsKeyboardFocused: true })
        {
            Keyboard.ClearFocus();
        }
    }

    private static void OnKeysChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (UIElementAutomationPeer.FromElement((UIElement)d) is Peer peer)
        {
            peer.RaiseValueChanged(string.Join('+', (IReadOnlyList<string>?)e.OldValue ?? []));
        }
    }

    private static KeyModifiers ToKeyModifiers(ModifierKeys modifiers)
    {
        var result = KeyModifiers.None;
        if ((modifiers & ModifierKeys.Control) != 0)
        {
            result |= KeyModifiers.Control;
        }

        if ((modifiers & ModifierKeys.Alt) != 0)
        {
            result |= KeyModifiers.Alt;
        }

        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            result |= KeyModifiers.Shift;
        }

        if ((modifiers & ModifierKeys.Windows) != 0)
        {
            result |= KeyModifiers.Windows;
        }

        return result;
    }

    /// <summary>Tells screen readers what the field is and which shortcut it holds, and lets them start recording.</summary>
    private sealed class Peer(ShortcutRecorder owner) : FrameworkElementAutomationPeer(owner), IValueProvider, IInvokeProvider
    {
        private ShortcutRecorder Recorder => (ShortcutRecorder)Owner;

        public string Value => Recorder.Shortcut;

        /// <summary>A shortcut is pressed, not written.</summary>
        public bool IsReadOnly => true;

        public void SetValue(string value) => throw new InvalidOperationException("A shortcut is recorded from the keyboard.");

        public void Invoke()
        {
            if (!IsEnabled())
            {
                throw new ElementNotEnabledException();
            }

            // Answer first: recording moves the focus.
            Recorder.Dispatcher.InvokeAsync(() => Recorder.Focus());
        }

        public void RaiseValueChanged(string old) => RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, old, Value);

        public override object? GetPattern(PatternInterface patternInterface) =>
            patternInterface is PatternInterface.Value or PatternInterface.Invoke ? this : base.GetPattern(patternInterface);

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

        protected override string GetLocalizedControlTypeCore() => KitStrings.Hotkey_ControlType;

        protected override string GetClassNameCore() => nameof(ShortcutRecorder);
    }
}
