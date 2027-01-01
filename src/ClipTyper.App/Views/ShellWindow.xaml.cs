using ClipTyper.Presentation.ViewModels;
using DesktopKit.App.Shell;
using Microsoft.UI.Xaml.Input;
using Windows.Foundation;

namespace ClipTyper.App.Views;

/// <summary>The main window: the editor, settings and about pages, and what typing is doing.</summary>
public sealed partial class ShellWindow
{
    public ShellWindow(ShellViewModel viewModel, PageViews views)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        Views = views ?? throw new ArgumentNullException(nameof(views));
        InitializeComponent();
        ShellChrome.Apply(this, AppTitleBar, new Size(960, 680), new Size(680, 500));
    }

    public ShellViewModel ViewModel { get; }

    public PageViews Views { get; }

    /// <summary>Stops typing, as the button does; a key the page takes for itself, such as in the shortcut field, never gets here.</summary>
    private void OnEscape(KeyboardAccelerator sender, KeyboardAcceleratorInvokedEventArgs args)
    {
        if (ViewModel.StopCommand.CanExecute(null))
        {
            ViewModel.StopCommand.Execute(null);
            args.Handled = true;
        }
    }
}
