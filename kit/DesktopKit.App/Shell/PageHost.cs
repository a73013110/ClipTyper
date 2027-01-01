using System.ComponentModel;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Motion;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.App.Shell;

/// <summary>
/// The pages of the main window, one on top of the other, of which the open one is shown. A page's view is made when it is
/// first opened, so the app starts without the others, and then stays, so a page keeps what the user did on it while another
/// is open. A page that opens slides in, unless the user has turned animation effects off.
/// </summary>
public sealed partial class PageHost : Grid
{
    public static readonly DependencyProperty NavigatorProperty =
        DependencyProperty.Register(nameof(Navigator), typeof(PageNavigator), typeof(PageHost), new PropertyMetadata(null, OnSourceChanged));

    public static readonly DependencyProperty ViewsProperty =
        DependencyProperty.Register(nameof(Views), typeof(PageViews), typeof(PageHost), new PropertyMetadata(null, OnSourceChanged));

    private readonly Dictionary<PageViewModel, UIElement> _made = [];
    private PageNavigator? _watched;

    public PageNavigator? Navigator
    {
        get => (PageNavigator?)GetValue(NavigatorProperty);
        set => SetValue(NavigatorProperty, value);
    }

    public PageViews? Views
    {
        get => (PageViews?)GetValue(ViewsProperty);
        set => SetValue(ViewsProperty, value);
    }

    private static void OnSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((PageHost)d).Build();

    private void Build()
    {
        foreach (var page in _watched?.Pages ?? [])
        {
            page.PropertyChanged -= OnPagePropertyChanged;
        }

        Children.Clear();
        _made.Clear();
        _watched = Views is null ? null : Navigator;
        foreach (var page in _watched?.Pages ?? [])
        {
            page.PropertyChanged += OnPagePropertyChanged;
            Show(page);
        }
    }

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PageViewModel.IsOpen) && sender is PageViewModel page)
        {
            Show(page);
            if (page.IsOpen)
            {
                MotionSystem.Enter(_made[page]);
            }
        }
    }

    private void Show(PageViewModel page)
    {
        if (!_made.TryGetValue(page, out var view))
        {
            if (!page.IsOpen)
            {
                return;
            }

            view = Views!.Create(page);
            _made.Add(page, view);
            Children.Add(view);
        }

        view.Visibility = page.IsOpen ? Visibility.Visible : Visibility.Collapsed;
    }
}
