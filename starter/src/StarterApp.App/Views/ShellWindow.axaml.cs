using Avalonia.Controls;
using StarterApp.Presentation.ViewModels;

namespace StarterApp.App.Views;

/// <summary>The main window. All behavior lives in <see cref="ShellViewModel"/>; this class only connects the two.</summary>
public partial class ShellWindow : Window
{
    public ShellWindow(ShellViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
    }
}
