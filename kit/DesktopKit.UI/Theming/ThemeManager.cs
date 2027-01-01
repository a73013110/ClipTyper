using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using DesktopKit.UI.Interop;
using Microsoft.Win32;

namespace DesktopKit.UI.Theming;

/// <summary>
/// Keeps an app in the theme the user wants, by default the one Windows uses: loads the matching palette (light, dark or
/// high contrast) into the given resources and gives each tracked window the matching title bar and backdrop. Follows
/// changes while the app runs, as long as it tracks at least one window.
/// </summary>
public sealed class ThemeManager
{
    private const string PersonalizeKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    private static readonly string PaletteBase =
        $"pack://application:,,,/{typeof(ThemeManager).Assembly.GetName().Name};component/Themes/Palettes/";

    private readonly ResourceDictionary _resources;
    private readonly List<Window> _windows = [];
    private ResourceDictionary? _palette;
    private AppTheme? _requested;
    private bool _refreshQueued;

    /// <param name="resources">Usually <c>Application.Current.Resources</c>; the palette goes in front of its merged dictionaries.</param>
    /// <param name="requested">The initial <see cref="RequestedTheme"/>.</param>
    public ThemeManager(ResourceDictionary resources, AppTheme? requested = null)
    {
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _requested = requested;
        Refresh();
    }

    /// <summary>The theme to use whatever Windows uses; <see langword="null"/> follows Windows.</summary>
    public AppTheme? RequestedTheme
    {
        get => _requested;
        set
        {
            if (value != _requested)
            {
                _requested = value;
                Refresh();
            }
        }
    }

    /// <summary>The theme in use.</summary>
    public AppTheme Theme { get; private set; }

    /// <summary>The theme Windows asks apps to use now.</summary>
    public static AppTheme DetectSystemTheme() =>
        SystemParameters.HighContrast ? AppTheme.HighContrast
        : Registry.GetValue(PersonalizeKey, "AppsUseLightTheme", null) is 0 ? AppTheme.Dark
        : AppTheme.Light;

    /// <summary>
    /// Applies the theme to a window's frame and background now and whenever it changes, and listens through the window for
    /// changes in Windows. Creates the window's handle, so this also works for a window that is not shown yet.
    /// </summary>
    public void Track(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        var handle = new WindowInteropHelper(window).EnsureHandle();
        HwndSource.FromHwnd(handle).AddHook(WindowProc);
        window.Closed += (_, _) => _windows.Remove(window);
        _windows.Add(window);
        ApplyTo(window);
    }

    /// <summary>The user's contrast theme is there for readability, so it beats any other choice.</summary>
    internal static AppTheme Resolve(AppTheme? requested, AppTheme system) =>
        system == AppTheme.HighContrast ? system : requested ?? system;

    private void Refresh()
    {
        var theme = Resolve(_requested, DetectSystemTheme());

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

        _palette = palette;
        Theme = theme;
        _windows.ForEach(ApplyTo);
    }

    /// <summary>
    /// Windows 11 draws Mica behind the whole window, title bar included, wherever the window leaves it visible. Elsewhere the
    /// palette's window color takes its place. A contrast theme gets its own colors and no material.
    /// </summary>
    private void ApplyTo(Window window)
    {
        var source = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle);
        var usesPalette = Theme != AppTheme.HighContrast;
        var hasBackdrop = WindowFrame.SetBackdrop(source.Handle, usesPalette);
        Color? caption = usesPalette && !hasBackdrop && _palette?["Brush.Window"] is SolidColorBrush brush ? brush.Color : null;
        WindowFrame.SetTitleBar(source.Handle, darkMode: Theme == AppTheme.Dark, caption);

        source.CompositionTarget!.BackgroundColor = hasBackdrop ? Colors.Transparent : SystemColors.WindowColor;
        if (hasBackdrop)
        {
            window.Background = Brushes.Transparent;
        }
        else
        {
            window.ClearValue(Control.BackgroundProperty); // Back to the color its style gives it.
        }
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
