using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace DesktopKit.UI.Controls;

/// <summary>
/// One line of a settings group: a title and optional description on the left, the control on the right. Screen readers get
/// both with the control, unless it says itself what it is, like a button with a text.
/// </summary>
public class SettingRow : HeaderedContentControl
{
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingRow), new FrameworkPropertyMetadata(null));

    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);

        // While XAML is read, the control comes before its own properties; OnInitialized looks at it once it is complete.
        if (IsInitialized)
        {
            DescribeContent();
        }
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        DescribeContent();
    }

    private void DescribeContent()
    {
        if (Content is Control control and not ContentControl { HasContent: true })
        {
            Describe(control, AutomationProperties.NameProperty, nameof(Header));
            Describe(control, AutomationProperties.HelpTextProperty, nameof(Description));
        }
    }

    private void Describe(Control control, DependencyProperty property, string source)
    {
        if (control.ReadLocalValue(property) == DependencyProperty.UnsetValue)
        {
            _ = control.SetBinding(property, new Binding(source) { Source = this, TargetNullValue = string.Empty });
        }
    }
}
