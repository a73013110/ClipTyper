using System.ComponentModel;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>
/// The pages of the main window, of which exactly one is open. The first is home: it opens with the app and whenever
/// another page closes, unless that one belongs to a page (<see cref="PageViewModel.Parent"/>), which then opens again. The
/// window draws its buttons and its content from these lists, so a new page is only registered.
/// </summary>
public sealed class PageNavigator
{
    /// <param name="pages">In the order they were registered (<see cref="ServiceCollectionExtensions.AddPage"/>).</param>
    public PageNavigator(IEnumerable<PageViewModel> pages)
    {
        ArgumentNullException.ThrowIfNull(pages);
        Pages = [.. pages];
        if (Pages.Count == 0)
        {
            throw new ArgumentException("An app needs at least one page.", nameof(pages));
        }

        Home.IsOpen = true;
        foreach (var page in Pages)
        {
            page.PropertyChanged += OnPagePropertyChanged;
        }
    }

    public IReadOnlyList<PageViewModel> Pages { get; }

    public PageViewModel Home => Pages[0];

    /// <summary>The pages that need a button: all but home, which closing another one leads to, and those another page leads to.</summary>
    public IEnumerable<PageViewModel> Others => Pages.Skip(1).Where(page => page.Parent is null);

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PageViewModel.IsOpen))
        {
            return;
        }

        if (sender is PageViewModel { IsOpen: true } opened)
        {
            foreach (var page in Pages)
            {
                page.IsOpen = page == opened;
            }
        }
        else if (sender is PageViewModel closed && !Pages.Any(page => page.IsOpen))
        {
            (Pages.FirstOrDefault(page => page.GetType() == closed.Parent) ?? Home).IsOpen = true;
        }
    }
}
