using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.UI.Controls;

/// <summary>A titled group of <see cref="SettingRow"/>s on one card, with an icon beside its title and a line between the rows.</summary>
[TemplateVisualState(GroupName = "IconStates", Name = "IconVisible")]
[TemplateVisualState(GroupName = "IconStates", Name = "IconCollapsed")]
public partial class SettingsGroup : ItemsControl
{
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(SettingsGroup), new PropertyMetadata(null));

    public static readonly DependencyProperty GlyphProperty =
        DependencyProperty.Register(nameof(Glyph), typeof(string), typeof(SettingsGroup), new PropertyMetadata(string.Empty, OnGlyphChanged));

    public SettingsGroup()
    {
        DefaultStyleKey = typeof(SettingsGroup);
    }

    public string? Header
    {
        get => (string?)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    /// <summary>A character of the icon font; without one, the title stands alone.</summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        ShowIcon();
    }

    protected override void OnItemsChanged(object e)
    {
        base.OnItemsChanged(e);
        for (var i = 0; i < Items.Count; i++)
        {
            if (Items[i] is SettingRow row)
            {
                row.HasDivider = i > 0;
            }
        }
    }

    private static void OnGlyphChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((SettingsGroup)d).ShowIcon();

    private void ShowIcon() =>
        _ = VisualStateManager.GoToState(this, string.IsNullOrEmpty(Glyph) ? "IconCollapsed" : "IconVisible", false);
}
