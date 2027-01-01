using ClipTyper.Presentation.ViewModels;

namespace ClipTyper.App.Views;

public sealed partial class SettingsView
{
    public SettingsView(SettingsViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
    }

    public SettingsViewModel ViewModel { get; }
}
