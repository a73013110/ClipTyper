using DesktopKit.UI.Controls;
using DesktopKit.UI.Interop;
using Microsoft.UI;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.Win32;
using Windows.UI.ViewManagement;
using WinRT.Interop;
using Color = Windows.UI.Color;

namespace DesktopKit.UI.Theming;

/// <summary>
/// Keeps an app in the theme the user wants, by default the one Windows uses: gives the content of each tracked window
/// WinUI's light or dark resources, and the frame, caption buttons and backdrop that go with them. Follows changes in Windows
/// while the app runs, as long as it tracks at least one window.
/// </summary>
public sealed class ThemeManager
{
    private const string PersonalizeKey = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    // What Windows 11 draws behind a window without Mica (SolidBackgroundFillColorBase).
    private static readonly Color LightWindow = new() { A = 0xFF, R = 0xF3, G = 0xF3, B = 0xF3 };
    private static readonly Color DarkWindow = new() { A = 0xFF, R = 0x20, G = 0x20, B = 0x20 };

    private readonly List<Window> _windows = [];
    private AppTheme? _requested;
    private bool _refreshQueued;

    /// <param name="requested">The initial <see cref="RequestedTheme"/>.</param>
    public ThemeManager(AppTheme? requested = null)
    {
        _requested = requested;
        Theme = Resolve(requested, DetectSystemTheme());
    }

    /// <summary>Raised after <see cref="Theme"/> changes, or the colors of the contrast theme do.</summary>
    public event EventHandler? Changed;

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

    /// <summary>The theme in use as WinUI has it, for content in a window that is not tracked.</summary>
    public ElementTheme ElementTheme => Theme switch
    {
        AppTheme.Light => ElementTheme.Light,
        AppTheme.Dark => ElementTheme.Dark,
        _ => ElementTheme.Default, // WinUI draws the contrast theme's colors by itself.
    };

    /// <summary>The theme Windows asks apps to use now.</summary>
    public static AppTheme DetectSystemTheme() =>
        new AccessibilitySettings().HighContrast ? AppTheme.HighContrast
        : Registry.GetValue(PersonalizeKey, "AppsUseLightTheme", null) is 0 ? AppTheme.Dark
        : AppTheme.Light;

    /// <summary>
    /// Applies the theme to a window now and whenever it changes, and listens through the window for changes in Windows. Works
    /// for a window that is not shown yet; call it once the window has its content.
    /// </summary>
    public void Track(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        WindowHook.Of(window).Add(OnMessage);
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

        // High contrast colors can change without the theme changing, so that one is always applied again.
        if (theme == Theme && theme != AppTheme.HighContrast)
        {
            return;
        }

        Theme = theme;
        _windows.ForEach(ApplyTo);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void ApplyTo(Window window)
    {
        var root = window.Content as FrameworkElement;
        root?.RequestedTheme = ElementTheme;
        WindowFrame.SetDarkMode(WindowNative.GetWindowHandle(window), Theme == AppTheme.Dark);

        if (window is OverlayWindow overlay)
        {
            overlay.ApplyTheme(Theme);
        }
        else
        {
            ApplyBackdrop(window, root);
        }

        if (window.ExtendsContentIntoTitleBar)
        {
            PaintCaptionButtons(window.AppWindow.TitleBar);
        }
    }

    /// <summary>
    /// Windows 11 draws Mica behind the window, title bar included, wherever the content leaves it visible; it draws a plain
    /// color instead while the window is inactive or transparency effects are off. Older Windows, and a contrast theme, get
    /// the color of the window in the theme.
    /// </summary>
    private void ApplyBackdrop(Window window, FrameworkElement? root)
    {
        Brush? background = null;
        if (Theme != AppTheme.HighContrast && MicaController.IsSupported())
        {
            if (window.SystemBackdrop is not MicaBackdrop)
            {
                window.SystemBackdrop = new MicaBackdrop();
            }
        }
        else
        {
            window.SystemBackdrop = null;
            background = new SolidColorBrush(Theme switch
            {
                AppTheme.Light => LightWindow,
                AppTheme.Dark => DarkWindow,
                _ => new UISettings().UIElementColor(UIElementType.Window),
            });
        }

        switch (root)
        {
            case Panel panel:
                panel.Background = background;
                break;
            case Control control:
                control.Background = background;
                break;
        }
    }

    /// <summary>The window's own buttons (minimize, maximize, close) over content that reaches into the title bar.</summary>
    private void PaintCaptionButtons(AppWindowTitleBar titleBar)
    {
        if (Theme == AppTheme.HighContrast)
        {
            // Back to the contrast theme's own colors.
            titleBar.ButtonBackgroundColor = titleBar.ButtonInactiveBackgroundColor = null;
            titleBar.ButtonForegroundColor = titleBar.ButtonHoverForegroundColor = titleBar.ButtonPressedForegroundColor = null;
            titleBar.ButtonHoverBackgroundColor = titleBar.ButtonPressedBackgroundColor = titleBar.ButtonInactiveForegroundColor = null;
            return;
        }

        var dark = Theme == AppTheme.Dark;
        var ink = dark ? Colors.White : Colors.Black;
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
        titleBar.ButtonForegroundColor = ink;
        titleBar.ButtonHoverForegroundColor = ink;
        titleBar.ButtonPressedForegroundColor = ink;
        titleBar.ButtonHoverBackgroundColor = dark ? ColorHelper.FromArgb(0x0F, 0xFF, 0xFF, 0xFF) : ColorHelper.FromArgb(0x09, 0x00, 0x00, 0x00);
        titleBar.ButtonPressedBackgroundColor = dark ? ColorHelper.FromArgb(0x0A, 0xFF, 0xFF, 0xFF) : ColorHelper.FromArgb(0x06, 0x00, 0x00, 0x00);
        titleBar.ButtonInactiveForegroundColor = dark ? ColorHelper.FromArgb(0x5D, 0xFF, 0xFF, 0xFF) : ColorHelper.FromArgb(0x5C, 0x00, 0x00, 0x00);
    }

    private nint OnMessage(uint message, nint wParam, nint lParam, ref bool handled)
    {
        // Windows broadcasts several of these for one change; refresh once, after the burst, rather than in the middle of it.
        if (message is NativeMethods.WM_SETTINGCHANGE or NativeMethods.WM_SYSCOLORCHANGE or NativeMethods.WM_THEMECHANGED
            && !_refreshQueued)
        {
            _refreshQueued = DispatcherQueue.GetForCurrentThread().TryEnqueue(DispatcherQueuePriority.Low, () =>
            {
                _refreshQueued = false;
                Refresh();
            });
        }

        return 0;
    }
}
