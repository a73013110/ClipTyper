using DesktopKit.Presentation.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.App.Views;

public sealed partial class AboutView : UserControl
{
    public AboutView(AboutViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
    }

    public AboutViewModel ViewModel { get; }
}
