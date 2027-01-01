using DesktopKit.Core.Desktop;
using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>Reads Unicode text from the Windows clipboard, retrying while another app holds it open.</summary>
public sealed class Win32Clipboard : IClipboard
{
    private const int Attempts = 10;
    private const int RetryDelayMs = 25;

    public async Task<string?> GetTextAsync(CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            // Open and close happen synchronously on one thread, as the clipboard API requires.
            if (NativeMethods.OpenClipboard(0))
            {
                try
                {
                    return ReadOpenClipboard();
                }
                finally
                {
                    NativeMethods.CloseClipboard();
                }
            }

            await Task.Delay(RetryDelayMs, cancellationToken);
        }

        return null;
    }

    private static unsafe string? ReadOpenClipboard()
    {
        var handle = NativeMethods.GetClipboardData(NativeMethods.CF_UNICODETEXT);
        if (handle == 0)
        {
            return null;
        }

        var data = (char*)NativeMethods.GlobalLock(handle);
        if (data is null)
        {
            return null;
        }

        try
        {
            var capacity = (int)Math.Min((ulong)NativeMethods.GlobalSize(handle) / sizeof(char), int.MaxValue);
            var text = new ReadOnlySpan<char>(data, capacity);
            var end = text.IndexOf('\0');
            return new string(end >= 0 ? text[..end] : text);
        }
        finally
        {
            NativeMethods.GlobalUnlock(handle);
        }
    }
}
