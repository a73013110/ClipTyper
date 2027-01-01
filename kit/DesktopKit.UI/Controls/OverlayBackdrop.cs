using Microsoft.UI.Composition;
using Microsoft.UI.Composition.SystemBackdrops;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace DesktopKit.UI.Controls;

/// <summary>
/// Acrylic behind an <see cref="OverlayWindow"/>, the material of Windows 11's flyouts. WinUI's own acrylic turns into a plain
/// color while its window is inactive, which an overlay always is; this one stays.
/// </summary>
internal sealed partial class OverlayBackdrop : SystemBackdrop, IDisposable
{
    private readonly SystemBackdropConfiguration _configuration = new() { IsInputActive = true };
    private DesktopAcrylicController? _controller;

    public static bool IsSupported => DesktopAcrylicController.IsSupported();

    public void SetTheme(SystemBackdropTheme theme, bool isHighContrast)
    {
        _configuration.Theme = theme;
        _configuration.IsHighContrast = isHighContrast;
    }

    protected override void OnTargetConnected(ICompositionSupportsSystemBackdrop connectedTarget, XamlRoot xamlRoot)
    {
        base.OnTargetConnected(connectedTarget, xamlRoot);
        _controller = new DesktopAcrylicController();
        _controller.SetSystemBackdropConfiguration(_configuration);
        _ = _controller.AddSystemBackdropTarget(connectedTarget);
    }

    /// <summary>
    /// The window's own configuration does not apply: this backdrop keeps its own (<see cref="SetTheme"/>), which stays active.
    /// WinUI's default would throw here, for a backdrop that has its own controller.
    /// </summary>
    protected override void OnDefaultSystemBackdropConfigurationChanged(ICompositionSupportsSystemBackdrop target, XamlRoot xamlRoot)
    {
    }

    public void Dispose()
    {
        _controller?.Dispose();
        _controller = null;
    }

    protected override void OnTargetDisconnected(ICompositionSupportsSystemBackdrop disconnectedTarget)
    {
        base.OnTargetDisconnected(disconnectedTarget);
        if (_controller is not null)
        {
            _ = _controller.RemoveSystemBackdropTarget(disconnectedTarget);
            Dispose();
        }
    }
}
