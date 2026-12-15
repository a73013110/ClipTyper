using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using ClipTyper.Windows;

namespace ClipTyper.App.Theming;

/// <summary>
/// Keeps the app in the Windows theme: loads the matching palette (light, dark or high contrast) into the application
/// resources and draws each tracked window's title bar to match. Follows changes while the app runs.
/// </summary>
internal sealed class ThemeManager
{
    private const int WM_SYSCOLORCHANGE = 0x0015;
    private const int WM_SETTINGCHANGE = 0x001A;
    private const int WM_THEMECHANGED = 0x031A;

    private readonly ResourceDictionary _resources;
    private readonly List<Window> _windows = [];
    private ResourceDictionary? _palette;
    private AppTheme _theme;
    private bool _refreshQueued;

    public ThemeManager(ResourceDictionary resources)
    {
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        Refresh();
    }

    private enum AppTheme
    {
        Light,
        Dark,
        HighContrast,
    }

    /// <summary>Applies the theme to a window's title bar now and whenever the Windows theme changes.</summary>
    public void Track(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.SourceInitialized += (_, _) =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            HwndSource.FromHwnd(handle).AddHook(WindowProc);
            ApplyFrame(handle);
        };
        window.Closed += (_, _) => _windows.Remove(window);
        _windows.Add(window);
    }

    private static AppTheme Detect() =>
        SystemParameters.HighContrast ? AppTheme.HighContrast
        : DesktopTheme.AppsUseLightTheme() ? AppTheme.Light
        : AppTheme.Dark;

    private void Refresh()
    {
        var theme = Detect();

        // High contrast colors can change without the theme changing, so that palette is always reloaded.
        if (_palette is not null && theme == _theme && theme != AppTheme.HighContrast)
        {
            return;
        }

        var palette = new ResourceDictionary { Source = new Uri($"/ClipTyper;component/Themes/{theme}.xaml", UriKind.Relative) };
        var index = _palette is null ? -1 : _resources.MergedDictionaries.IndexOf(_palette);
        if (index < 0)
        {
            _resources.MergedDictionaries.Insert(0, palette);
        }
        else
        {
            _resources.MergedDictionaries[index] = palette;
        }

        _palette = palette;
        _theme = theme;
        foreach (var window in _windows)
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle != 0)
            {
                ApplyFrame(handle);
            }
        }
    }

    private void ApplyFrame(nint handle)
    {
        // In high contrast the system draws the title bar in the contrast theme's colors.
        uint? caption = _theme != AppTheme.HighContrast && _palette?["Color.Window"] is Color color
            ? DesktopTheme.ToColorRef(color.R, color.G, color.B)
            : null;
        DesktopTheme.ApplyWindowFrame(handle, darkMode: _theme == AppTheme.Dark, caption);
    }

    private nint WindowProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        // Windows broadcasts several of these for one change; WPF also updates SystemParameters from them, so refresh
        // once, after the burst, rather than in the middle of it.
        if ((message is WM_SETTINGCHANGE or WM_SYSCOLORCHANGE or WM_THEMECHANGED) && !_refreshQueued)
        {
            _refreshQueued = true;
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () =>
            {
                _refreshQueued = false;
                Refresh();
            });
        }

        return 0;
    }
}
