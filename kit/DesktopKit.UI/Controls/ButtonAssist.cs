using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace DesktopKit.UI.Controls;

/// <summary>
/// Attached properties read by the shared button template (Themes/Controls/Buttons.axaml), so one template serves every
/// variant instead of one copied template per variant.
/// </summary>
public static class ButtonAssist
{
    /// <summary>Name of the icon (<see cref="SymbolIcon.Symbol"/>) shown before the button's content.</summary>
    public static readonly AttachedProperty<string?> IconProperty =
        AvaloniaProperty.RegisterAttached<Button, string?>("Icon", typeof(ButtonAssist));

    /// <summary>Laid over the background while the pointer is over the button.</summary>
    public static readonly AttachedProperty<IBrush?> HoverBackgroundProperty =
        AvaloniaProperty.RegisterAttached<Button, IBrush?>("HoverBackground", typeof(ButtonAssist));

    /// <summary>Laid over the background while the button is pressed.</summary>
    public static readonly AttachedProperty<IBrush?> PressedBackgroundProperty =
        AvaloniaProperty.RegisterAttached<Button, IBrush?>("PressedBackground", typeof(ButtonAssist));

    /// <summary>Laid over the background while a toggle button is on.</summary>
    public static readonly AttachedProperty<IBrush?> CheckedBackgroundProperty =
        AvaloniaProperty.RegisterAttached<Button, IBrush?>("CheckedBackground", typeof(ButtonAssist));

    public static string? GetIcon(Button element) => element.GetValue(IconProperty);

    public static void SetIcon(Button element, string? value) => element.SetValue(IconProperty, value);

    public static IBrush? GetHoverBackground(Button element) => element.GetValue(HoverBackgroundProperty);

    public static void SetHoverBackground(Button element, IBrush? value) => element.SetValue(HoverBackgroundProperty, value);

    public static IBrush? GetPressedBackground(Button element) => element.GetValue(PressedBackgroundProperty);

    public static void SetPressedBackground(Button element, IBrush? value) => element.SetValue(PressedBackgroundProperty, value);

    public static IBrush? GetCheckedBackground(Button element) => element.GetValue(CheckedBackgroundProperty);

    public static void SetCheckedBackground(Button element, IBrush? value) => element.SetValue(CheckedBackgroundProperty, value);
}
