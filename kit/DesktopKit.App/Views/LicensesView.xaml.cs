using DesktopKit.Presentation.ViewModels;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.App.Views;

public sealed partial class LicensesView : UserControl
{
    public LicensesView(LicensesViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
    }

    public LicensesViewModel ViewModel { get; }

    /// <summary>A package's name may break after each dot, where there is no room for it on one line.</summary>
    public static string Breakable(string name) => name.Replace(".", ".\u200B", StringComparison.Ordinal);
}
