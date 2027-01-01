using DesktopKit.App.Shell;
using StarterApp.Presentation.ViewModels;
using Windows.Foundation;

namespace StarterApp.App.Views;

/// <summary>The main window. All behavior lives in <see cref="ShellViewModel"/>; this class only connects the two.</summary>
public sealed partial class ShellWindow
{
    public ShellWindow(ShellViewModel viewModel, PageViews views)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        Views = views ?? throw new ArgumentNullException(nameof(views));
        InitializeComponent();
        ShellChrome.Apply(this, AppTitleBar, new Size(920, 640), new Size(640, 460));
    }

    public ShellViewModel ViewModel { get; }

    public PageViews Views { get; }
}
