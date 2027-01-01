using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.UI.Controls;

/// <summary>
/// One line of a <see cref="SettingsGroup"/>: a title and optional description on the left, the control on the right. Screen
/// readers get both with the control, unless it says itself what it is, like a button with a text.
/// </summary>
[TemplateVisualState(GroupName = "CommonStates", Name = "Normal")]
[TemplateVisualState(GroupName = "CommonStates", Name = "Disabled")]
[TemplateVisualState(GroupName = "DescriptionStates", Name = "DescriptionVisible")]
[TemplateVisualState(GroupName = "DescriptionStates", Name = "DescriptionCollapsed")]
[TemplateVisualState(GroupName = "DividerStates", Name = "DividerVisible")]
[TemplateVisualState(GroupName = "DividerStates", Name = "DividerCollapsed")]
public partial class SettingRow : ContentControl
{
    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(SettingRow), new PropertyMetadata(null, OnTextChanged));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingRow), new PropertyMetadata(null, OnTextChanged));

    /// <summary>The control this row named for screen readers; it goes on following the row.</summary>
    private Control? _described;

    public SettingRow()
    {
        DefaultStyleKey = typeof(SettingRow);
        IsEnabledChanged += (_, _) => UpdateStates();
    }

    public string? Header
    {
        get => (string?)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>A line above the row, which sets it off from the one before.</summary>
    internal bool HasDivider
    {
        get;
        set
        {
            field = value;
            UpdateStates();
        }
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        UpdateStates();
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);
        DescribeContent();
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var row = (SettingRow)d;
        row.UpdateStates();
        row.DescribeContent();
    }

    private void UpdateStates()
    {
        _ = VisualStateManager.GoToState(this, IsEnabled ? "Normal" : "Disabled", false);
        _ = VisualStateManager.GoToState(this, string.IsNullOrEmpty(Description) ? "DescriptionCollapsed" : "DescriptionVisible", false);
        _ = VisualStateManager.GoToState(this, HasDivider ? "DividerVisible" : "DividerCollapsed", false);
    }

    private void DescribeContent()
    {
        if (Content is not Control control || control is ContentControl { Content: not null })
        {
            return;
        }

        // Only a name the control was not given by its page.
        if (control == _described || control.ReadLocalValue(AutomationProperties.NameProperty) == DependencyProperty.UnsetValue)
        {
            AutomationProperties.SetName(control, Header ?? string.Empty);
            AutomationProperties.SetHelpText(control, Description ?? string.Empty);
            _described = control;
        }
    }
}
