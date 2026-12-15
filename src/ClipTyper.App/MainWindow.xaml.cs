using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using ClipTyper.App.ViewModels;
using ClipTyper.Core.Input;
using ClipTyper.Windows;

namespace ClipTyper.App;

public partial class MainWindow : Window
{
    private const int HotkeyId = 0x4354; // Any id unique within this window.

    private readonly MainViewModel _viewModel;
    private GlobalHotkey? _hotkey;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(handle).AddHook(WindowProc);
        _hotkey = new GlobalHotkey(handle, HotkeyId);
        _viewModel.AttachHotkey(_hotkey);
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.Dispose();
        base.OnClosed(e);
    }

    private nint WindowProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (_hotkey?.IsHotkeyMessage(message, wParam) == true)
        {
            handled = true;
            _ = _viewModel.OnHotkeyPressedAsync();
        }

        return 0;
    }

    private void OnHotkeyBoxPreviewKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.Tab)
        {
            return; // Keep keyboard navigation working.
        }

        e.Handled = true;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift
            or Key.LWin or Key.RWin)
        {
            return; // Wait for the main key of the combination.
        }

        var modifiers = KeyModifiers.None;
        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        {
            modifiers |= KeyModifiers.Control;
        }

        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Alt))
        {
            modifiers |= KeyModifiers.Alt;
        }

        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            modifiers |= KeyModifiers.Shift;
        }

        if (Keyboard.Modifiers.HasFlag(ModifierKeys.Windows))
        {
            modifiers |= KeyModifiers.Windows;
        }

        _viewModel.TrySetHotkey(modifiers, (ushort)KeyInterop.VirtualKeyFromKey(key));
    }

    private void OnHotkeyBoxGotFocus(object sender, KeyboardFocusChangedEventArgs e) => _viewModel.SuspendHotkey();

    private void OnHotkeyBoxLostFocus(object sender, KeyboardFocusChangedEventArgs e) => _viewModel.ResumeHotkey();
}
