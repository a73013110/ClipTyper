using System.Runtime.InteropServices;
using System.Windows.Input;
using DesktopKit.App.Native;
using DesktopKit.Core.Input;
using DesktopKit.Presentation.Resources;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Windows.System;

namespace DesktopKit.App.Controls;

/// <summary>
/// Shows a keyboard shortcut as key caps and records a new one: click it, or tab to it, then press the combination.
/// <see cref="IsRecording"/> is <see langword="true"/> while it listens; setting it to <see langword="false"/> ends
/// recording. Esc cancels, Tab moves on, and Enter or Space records again. Each combination is passed to
/// <see cref="Command"/> as a <see cref="KeyCombination"/>.
/// </summary>
[TemplatePart(Name = PromptPart, Type = typeof(TextBlock))]
[TemplateVisualState(GroupName = "CommonStates", Name = "Normal")]
[TemplateVisualState(GroupName = "CommonStates", Name = "PointerOver")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Disabled")]
[TemplateVisualState(GroupName = "RecordingStates", Name = "Idle")]
[TemplateVisualState(GroupName = "RecordingStates", Name = "Recording")]
public sealed partial class ShortcutRecorder : Control
{
    public static readonly DependencyProperty KeysProperty =
        DependencyProperty.Register(nameof(Keys), typeof(object), typeof(ShortcutRecorder), new PropertyMetadata(null, OnKeysChanged));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(ShortcutRecorder), new PropertyMetadata(null));

    public static readonly DependencyProperty IsRecordingProperty =
        DependencyProperty.Register(nameof(IsRecording), typeof(bool), typeof(ShortcutRecorder), new PropertyMetadata(false, OnIsRecordingChanged));

    private const string PromptPart = "PART_Prompt";

    /// <summary>UIA_E_ELEMENTNOTENABLED, what screen readers expect of a control that is turned off.</summary>
    private const int ElementNotEnabled = unchecked((int)0x80040200);

    private bool _isPointerOver;

    public ShortcutRecorder()
    {
        DefaultStyleKey = typeof(ShortcutRecorder);
        IsTabStop = true;
        IsEnabledChanged += (_, _) => ShowState();
    }

    /// <summary>Labels of the current shortcut's keys, e.g. Ctrl, Shift, V: a list of <see cref="string"/>.</summary>
    public object? Keys
    {
        get => GetValue(KeysProperty);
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
    private string Shortcut => Keys is IEnumerable<string> keys ? string.Join('+', keys) : string.Empty;

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        if (GetTemplateChild(PromptPart) is TextBlock prompt)
        {
            prompt.Text = KitStrings.Hotkey_Prompt;
        }

        ShowState();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    protected override void OnPointerEntered(PointerRoutedEventArgs e)
    {
        base.OnPointerEntered(e);
        _isPointerOver = true;
        ShowState();
    }

    protected override void OnPointerExited(PointerRoutedEventArgs e)
    {
        base.OnPointerExited(e);
        _isPointerOver = false;
        ShowState();
    }

    protected override void OnPointerPressed(PointerRoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPointerPressed(e);
        _ = Focus(FocusState.Pointer);
        IsRecording = true;
        e.Handled = true;
    }

    protected override void OnGotFocus(RoutedEventArgs e)
    {
        base.OnGotFocus(e);

        // Reached with Tab or a click; focus that only comes back with the window does not start recording.
        if (FocusState is FocusState.Keyboard or FocusState.Pointer)
        {
            IsRecording = true;
        }
    }

    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        IsRecording = false;
    }

    protected override void OnPreviewKeyDown(KeyRoutedEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        base.OnPreviewKeyDown(e);
        var key = e.Key;
        if (key == VirtualKey.Tab)
        {
            return; // Keep keyboard navigation working.
        }

        if (!IsRecording)
        {
            if (key is VirtualKey.Enter or VirtualKey.Space)
            {
                IsRecording = true;
                e.Handled = true;
            }

            return;
        }

        e.Handled = true; // Nothing else in the window gets a key while one is being recorded.
        switch (key)
        {
            case VirtualKey.Escape:
                IsRecording = false;
                return;
            case VirtualKey.Control or VirtualKey.LeftControl or VirtualKey.RightControl or VirtualKey.Menu or VirtualKey.LeftMenu
                or VirtualKey.RightMenu or VirtualKey.Shift or VirtualKey.LeftShift or VirtualKey.RightShift or VirtualKey.LeftWindows
                or VirtualKey.RightWindows:
                return; // Wait for the main key of the combination.
        }

        var combination = new KeyCombination(CurrentModifiers(), (ushort)key);
        if (Command?.CanExecute(combination) == true)
        {
            Command.Execute(combination);
        }
    }

    private static KeyModifiers CurrentModifiers()
    {
        static bool IsDown(int key) => NativeMethods.GetKeyState(key) < 0;

        var result = KeyModifiers.None;
        if (IsDown(NativeMethods.VK_CONTROL))
        {
            result |= KeyModifiers.Control;
        }

        if (IsDown(NativeMethods.VK_MENU))
        {
            result |= KeyModifiers.Alt;
        }

        if (IsDown(NativeMethods.VK_SHIFT))
        {
            result |= KeyModifiers.Shift;
        }

        if (IsDown(NativeMethods.VK_LWIN) || IsDown(NativeMethods.VK_RWIN))
        {
            result |= KeyModifiers.Windows;
        }

        return result;
    }

    private static void OnIsRecordingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((ShortcutRecorder)d).ShowState();

    private static void OnKeysChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (FrameworkElementAutomationPeer.FromElement((UIElement)d) is Peer peer)
        {
            peer.RaiseValueChanged(e.OldValue is IEnumerable<string> old ? string.Join('+', old) : string.Empty);
        }
    }

    private void ShowState()
    {
        _ = VisualStateManager.GoToState(this, !IsEnabled ? "Disabled" : _isPointerOver ? "PointerOver" : "Normal", false);
        _ = VisualStateManager.GoToState(this, IsRecording ? "Recording" : "Idle", false);
    }

    /// <summary>Tells screen readers what the field is and which shortcut it holds, and lets them start recording.</summary>
    private sealed partial class Peer(ShortcutRecorder owner) : FrameworkElementAutomationPeer(owner), IValueProvider, IInvokeProvider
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
                Marshal.ThrowExceptionForHR(ElementNotEnabled); // What UI Automation reports for a control that is turned off.
            }

            // Answer first: recording moves the focus.
            _ = Recorder.DispatcherQueue.TryEnqueue(() =>
            {
                _ = Recorder.Focus(FocusState.Keyboard);
                Recorder.IsRecording = true;
            });
        }

        public void RaiseValueChanged(string old) => RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, old, Value);

        protected override object GetPatternCore(PatternInterface patternInterface) =>
            patternInterface is PatternInterface.Value or PatternInterface.Invoke ? this : base.GetPatternCore(patternInterface);

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

        protected override string GetLocalizedControlTypeCore() => KitStrings.Hotkey_ControlType;

        protected override string GetClassNameCore() => nameof(ShortcutRecorder);
    }
}
