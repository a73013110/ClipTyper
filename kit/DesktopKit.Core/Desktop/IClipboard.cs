namespace DesktopKit.Core.Desktop;

/// <summary>Reads text from the system clipboard.</summary>
public interface IClipboard
{
    /// <summary>The clipboard's text, or <see langword="null"/> when it holds no text or stays locked by another app.</summary>
    Task<string?> GetTextAsync(CancellationToken cancellationToken = default);
}
