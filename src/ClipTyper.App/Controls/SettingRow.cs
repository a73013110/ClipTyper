using System.Windows;
using System.Windows.Controls;

namespace ClipTyper.App.Controls;

/// <summary>One line of a settings group: a title and optional description on the left, the control on the right.</summary>
public sealed class SettingRow : HeaderedContentControl
{
    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(SettingRow), new FrameworkPropertyMetadata(null));

    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }
}
