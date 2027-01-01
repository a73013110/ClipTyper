using Avalonia;
using Avalonia.Controls;

namespace DesktopKit.UI.Controls;

/// <summary>A titled group of <see cref="SettingRow"/> lines on one card, with an icon beside its title.</summary>
public class SettingsGroup : ItemsControl
{
    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<SettingsGroup, string?>(nameof(Title));

    /// <summary>Name of the icon (<see cref="SymbolIcon.Symbol"/>) beside the title.</summary>
    public static readonly StyledProperty<string?> IconProperty =
        AvaloniaProperty.Register<SettingsGroup, string?>(nameof(Icon));

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>
    /// Rows are their own containers, so they are children of the panel itself and the first one knows it is first
    /// (<c>:nth-child(1)</c>, which has no divider).
    /// </summary>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return item is not Control;
    }
}
