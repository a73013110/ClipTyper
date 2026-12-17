using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using ClipTyper.UI.Interop;
using Microsoft.Win32;

namespace ClipTyper.UI.Theming;

/// <summary>
/// Keeps an app in the Windows theme: loads the matching palette (light, dark or high contrast) into the given
/// resources and draws each tracked window's title bar to match. Follows changes while the app runs.
/// </summary>
public sealed class ThemeManager
{
    private const string PersonalizeKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private static readonly string PaletteBase =
        $"pack://application:,,,/{typeof(ThemeManager).Assembly.GetName().Name};component/Themes/Palettes/";

    private readonly ResourceDictionary _resources;
    private readonly List<Window> _windows = [];
    private ResourceDictionary? _palette;
    private bool _refreshQueued;

    /// <param name="resources">Usually <c>Application.Current.Resources</c>; the palette goes in front of its merged dictionaries.</param>
    public ThemeManager(ResourceDictionary resources)
    {
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        Refresh();
    }

    /// <summary>Raised after the palette changed with the Windows theme.</summary>
    public event EventHandler? ThemeChanged;

    public AppTheme Theme { get; private set; }

    /// <summary>The theme Windows asks apps to use now.</summary>
    public static AppTheme DetectSystemTheme() =>
        SystemParameters.HighContrast ? AppTheme.HighContrast
        : Registry.GetValue(PersonalizeKey, "AppsUseLightTheme", null) is 0 ? AppTheme.Dark
        : AppTheme.Light;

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

    private void Refresh()
    {
        var theme = DetectSystemTheme();

        // High contrast colors can change without the theme changing, so that palette is always reloaded.
        if (_palette is not null && theme == Theme && theme != AppTheme.HighContrast)
        {
            return;
        }

        var palette = new ResourceDictionary { Source = new Uri($"{PaletteBase}{theme}.xaml", UriKind.Absolute) };
        var index = _palette is null ? -1 : _resources.MergedDictionaries.IndexOf(_palette);
        if (index < 0)
        {
            _resources.MergedDictionaries.Insert(0, palette);
        }
        else
        {
            _resources.MergedDictionaries[index] = palette;
        }

        var changed = _palette is not null;
        _palette = palette;
        Theme = theme;
        foreach (var window in _windows)
        {
            var handle = new WindowInteropHelper(window).Handle;
            if (handle != 0)
            {
                ApplyFrame(handle);
            }
        }

        if (changed)
        {
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void ApplyFrame(nint handle)
    {
        // In high contrast the system draws the title bar in the contrast theme's colors.
        Color? caption = Theme != AppTheme.HighContrast && _palette?["Brush.Window"] is SolidColorBrush brush ? brush.Color : null;
        WindowFrame.Apply(handle, darkMode: Theme == AppTheme.Dark, caption);
    }

    private nint WindowProc(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        // Windows broadcasts several of these for one change; WPF also updates SystemParameters from them, so refresh
        // once, after the burst, rather than in the middle of it.
        if (message is NativeMethods.WM_SETTINGCHANGE or NativeMethods.WM_SYSCOLORCHANGE or NativeMethods.WM_THEMECHANGED
            && !_refreshQueued)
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
