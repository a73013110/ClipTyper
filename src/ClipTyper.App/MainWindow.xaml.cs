using System.Windows;
using System.Windows.Interop;
using ClipTyper.App.ViewModels;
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
}
