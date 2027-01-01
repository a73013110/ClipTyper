using DesktopKit.Presentation.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.App.Controls;

/// <summary>The top of every page but the home page.</summary>
public sealed partial class PageHeader : UserControl
{
    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(nameof(ViewModel), typeof(PageViewModel), typeof(PageHeader), new PropertyMetadata(null));

    public PageHeader() => InitializeComponent();

    /// <summary>The page it heads.</summary>
    public PageViewModel? ViewModel
    {
        get => (PageViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }
}
