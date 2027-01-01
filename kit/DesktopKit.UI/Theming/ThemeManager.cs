using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using Avalonia.Threading;
using DesktopKit.UI.Motion;

namespace DesktopKit.UI.Theming;

/// <summary>
/// Keeps an app in the theme the user wants, by default the one Windows uses: picks the palette (light, dark or high contrast)
/// of the design system and gives each tracked window the matching backdrop, Mica where Windows offers it. Follows changes in
/// Windows while the app runs.
/// </summary>
public sealed class ThemeManager
{
    /// <summary>The variants of a contrast theme, one for each of the Fluent theme's palettes that the controls Avalonia draws use.</summary>
    public static ThemeVariant HighContrastDark { get; } = new("HighContrastDark", ThemeVariant.Dark);

    public static ThemeVariant HighContrastLight { get; } = new("HighContrastLight", ThemeVariant.Light);

    private readonly Application _app;
    private readonly List<Window> _windows = [];
    private readonly Dictionary<Window, IDisposable> _backgrounds = [];
    private AppTheme? _requested;
    private bool _refreshQueued;

    /// <param name="app">Its resources get the contrast palette; its variant is the theme.</param>
    /// <param name="requested">The initial <see cref="RequestedTheme"/>.</param>
    public ThemeManager(Application app, AppTheme? requested = null)
    {
        _app = app ?? throw new ArgumentNullException(nameof(app));
        _requested = requested;
        if (!MotionSystem.IsEnabled)
        {
            app.Styles.Add(MotionSystem.CreateStillStyles());
        }

        app.PlatformSettings?.ColorValuesChanged += (_, _) => QueueRefresh();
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
    public AppTheme DetectSystemTheme() => _app.PlatformSettings?.GetColorValues() switch
    {
        { ContrastPreference: ColorContrastPreference.High } => AppTheme.HighContrast,
        { ThemeVariant: PlatformThemeVariant.Dark } => AppTheme.Dark,
        _ => AppTheme.Light,
    };

    /// <summary>Gives a window the backdrop of the theme now and whenever it changes.</summary>
    public void Track(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        window.Closed += (_, _) =>
        {
            _windows.Remove(window);
            _backgrounds.Remove(window);
        };
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == TopLevel.ActualTransparencyLevelProperty)
            {
                ApplyBackground(window);
            }
        };
        _windows.Add(window);
        ApplyTo(window);
    }

    /// <summary>The user's contrast theme is there for readability, so it beats any other choice.</summary>
    internal static AppTheme Resolve(AppTheme? requested, AppTheme system) =>
        system == AppTheme.HighContrast ? system : requested ?? system;

    private void QueueRefresh()
    {
        // Windows sends several notices for one change; refresh once, after the burst.
        if (_refreshQueued)
        {
            return;
        }

        _refreshQueued = true;
        Dispatcher.UIThread.Post(() =>
        {
            _refreshQueued = false;
            Refresh();
        }, DispatcherPriority.Background);
    }

    private void Refresh()
    {
        Theme = Resolve(_requested, DetectSystemTheme());
        if (Theme == AppTheme.HighContrast)
        {
            // Contrast colors can change without the theme changing, so that palette is always made anew.
            var colors = HighContrastPalette.Current;
            var variant = HighContrastPalette.IsDark(colors) ? HighContrastDark : HighContrastLight;
            _app.Resources.ThemeDictionaries[variant] = HighContrastPalette.Create(colors);
            _app.RequestedThemeVariant = variant;
        }
        else
        {
            _app.RequestedThemeVariant = Theme == AppTheme.Dark ? ThemeVariant.Dark : ThemeVariant.Light;
        }

        _windows.ForEach(ApplyTo);
    }

    /// <summary>
    /// Windows 11 draws Mica behind the whole window, title bar included, wherever the window leaves it visible. Elsewhere the
    /// palette's window color takes its place. A contrast theme gets its own colors and no material.
    /// </summary>
    private void ApplyTo(Window window)
    {
        window.TransparencyLevelHint = Theme == AppTheme.HighContrast ? [WindowTransparencyLevel.None] : [WindowTransparencyLevel.Mica];
        ApplyBackground(window);
    }

    private void ApplyBackground(Window window)
    {
        if (window.ActualTransparencyLevel == WindowTransparencyLevel.Mica)
        {
            if (_backgrounds.Remove(window, out var binding))
            {
                binding.Dispose();
            }

            window.Background = Brushes.Transparent;
        }
        else if (!_backgrounds.ContainsKey(window))
        {
            _backgrounds[window] = window.Bind(TemplatedControl.BackgroundProperty, window.GetResourceObservable("Brush.Window"));
        }
    }
}
