namespace DesktopKit.Core.Desktop;

/// <summary>The user's web browser.</summary>
public interface IWebBrowser
{
    /// <summary>Shows a web page (http or https).</summary>
    /// <returns><see langword="false"/> when the system could not open a browser.</returns>
    bool Open(Uri address);
}
