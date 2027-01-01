using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;

namespace DesktopKit.UI.Controls;

/// <summary>
/// One line of a settings group: a title and optional description on the left, the control on the right. Screen readers get
/// both with the control, unless it says itself what it is, like a button with a text.
/// </summary>
public class SettingRow : HeaderedContentControl
{
    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<SettingRow, string?>(nameof(Description));

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Rows made in XAML of their own (e.g. <c>LoginStartupSettingRow</c>) look like every other row.</summary>
    protected override Type StyleKeyOverride => typeof(SettingRow);

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        // While XAML is read, the control comes before its own properties; OnInitialized looks at it once it is complete.
        if (change.Property == ContentProperty && IsInitialized)
        {
            DescribeContent();
        }
    }

    protected override void OnInitialized()
    {
        base.OnInitialized();
        DescribeContent();
    }

    private void DescribeContent()
    {
        if (Content is Control control and not ContentControl { Content: not null })
        {
            Describe(control, AutomationProperties.NameProperty, HeaderProperty);
            Describe(control, AutomationProperties.HelpTextProperty, DescriptionProperty);
        }
    }

    private void Describe(Control control, AvaloniaProperty target, AvaloniaProperty source)
    {
        if (!control.IsSet(target))
        {
            control.Bind(target, new Binding(source.Name) { Source = this, TargetNullValue = string.Empty });
        }
    }
}
