using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DesktopKit.Core.Input;

namespace DesktopKit.App.Controls;

/// <summary>
/// Shows a keyboard shortcut as key caps and records a new one: click it (or tab to it), then press the combination.
/// <see cref="IsRecording"/> is <see langword="true"/> while it listens; setting it to <see langword="false"/> ends
/// recording. Esc cancels, Tab moves on. Each combination is passed to <see cref="Command"/> as a <see cref="KeyCombination"/>.
/// </summary>
public sealed class ShortcutRecorder : Control
{
    public static readonly DependencyProperty KeysProperty =
        DependencyProperty.Register(nameof(Keys), typeof(IEnumerable), typeof(ShortcutRecorder), new FrameworkPropertyMetadata(null));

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
    public IEnumerable? Keys
    {
        get => (IEnumerable?)GetValue(KeysProperty);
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
}
