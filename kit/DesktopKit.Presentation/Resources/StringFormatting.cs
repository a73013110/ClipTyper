using System.Globalization;

namespace DesktopKit.Presentation.Resources;

/// <summary>Formats resource strings for the user's culture.</summary>
public static class StringFormatting
{
    public static string Format(this string format, params ReadOnlySpan<object?> args) =>
        string.Format(CultureInfo.CurrentCulture, format, args);
}
