using System.Globalization;
using Windows.Globalization.NumberFormatting;

namespace DesktopKit.UI.Controls;

/// <summary>
/// Has a <see cref="Microsoft.UI.Xaml.Controls.NumberBox"/> show its number with a unit, such as "15 ms", and read what the
/// user types with or without the unit. The box takes only a formatter that reads numbers too.
/// </summary>
internal sealed partial class UnitNumberFormatter(string? unit) : INumberFormatter2, INumberParser
{
    private readonly string _unit = unit?.Trim() ?? string.Empty;

    public string FormatInt(long value) => WithUnit(value);

    public string FormatUInt(ulong value) => WithUnit(value);

    public string FormatDouble(double value) => WithUnit(value);

    public long? ParseInt(string text) => long.TryParse(WithoutUnit(text), NumberStyles.Integer, CultureInfo.CurrentCulture, out var value) ? value : null;

    public ulong? ParseUInt(string text) => ulong.TryParse(WithoutUnit(text), NumberStyles.Integer, CultureInfo.CurrentCulture, out var value) ? value : null;

    public double? ParseDouble(string text) =>
        double.TryParse(WithoutUnit(text), NumberStyles.Float | NumberStyles.AllowThousands, CultureInfo.CurrentCulture, out var value) ? value : null;

    private string WithUnit(IFormattable value)
    {
        var number = value.ToString(null, CultureInfo.CurrentCulture);
        return _unit.Length == 0 ? number : $"{number} {_unit}";
    }

    private ReadOnlySpan<char> WithoutUnit(string text)
    {
        var number = text.AsSpan().Trim();
        return _unit.Length > 0 && number.EndsWith(_unit, StringComparison.OrdinalIgnoreCase) ? number[..^_unit.Length].TrimEnd() : number;
    }
}
