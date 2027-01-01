using StarterApp.Presentation.ViewModels;

namespace StarterApp.App.Views;

public sealed partial class HomeView
{
    public HomeView(HomeViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
    }

    public HomeViewModel ViewModel { get; }
}
