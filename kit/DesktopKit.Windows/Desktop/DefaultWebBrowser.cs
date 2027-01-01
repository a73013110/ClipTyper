using System.ComponentModel;
using System.Diagnostics;
using DesktopKit.Core.Desktop;

namespace DesktopKit.Windows.Desktop;

/// <summary>Opens web pages in the browser the user has chosen in Windows.</summary>
public sealed class DefaultWebBrowser : IWebBrowser
{
    public bool Open(Uri address)
    {
        ArgumentNullException.ThrowIfNull(address);

        // The Windows shell opens anything it is given, programs included, so only web addresses may get there.
        if (!address.IsAbsoluteUri || (address.Scheme != Uri.UriSchemeHttps && address.Scheme != Uri.UriSchemeHttp))
        {
            throw new ArgumentException($"'{address}' is not a web address.", nameof(address));
        }

        try
        {
            // No process comes back when a browser that already runs takes the page.
            using var process = Process.Start(new ProcessStartInfo(address.AbsoluteUri) { UseShellExecute = true });
            return true;
        }
        catch (Win32Exception)
        {
            return false; // No browser is set, or a policy forbids it.
        }
    }
}
