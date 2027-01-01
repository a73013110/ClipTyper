using System.ComponentModel;
using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Motion;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.App.Shell;

/// <summary>
/// The pages of the main window, one on top of the other, of which the open one is shown. Every page's view is made once and
/// stays, so a page keeps what the user did on it while another is open. A page that opens slides in, unless the user has
/// turned animation effects off.
/// </summary>
public sealed partial class PageHost : Grid
{
    public static readonly DependencyProperty NavigatorProperty =
        DependencyProperty.Register(nameof(Navigator), typeof(PageNavigator), typeof(PageHost), new PropertyMetadata(null, OnSourceChanged));

    public static readonly DependencyProperty ViewsProperty =
        DependencyProperty.Register(nameof(Views), typeof(PageViews), typeof(PageHost), new PropertyMetadata(null, OnSourceChanged));

    private readonly Dictionary<PageViewModel, UIElement> _shown = [];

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
        foreach (var page in _shown.Keys)
        {
            page.PropertyChanged -= OnPagePropertyChanged;
        }

        Children.Clear();
        _shown.Clear();
        if (Navigator is not { } navigator || Views is not { } views)
        {
            return;
        }

        foreach (var page in navigator.Pages)
        {
            var view = views.Create(page);
            view.Visibility = page.IsOpen ? Visibility.Visible : Visibility.Collapsed;
            Children.Add(view);
            _shown.Add(page, view);
            page.PropertyChanged += OnPagePropertyChanged;
        }
    }

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PageViewModel.IsOpen) || sender is not PageViewModel page || !_shown.TryGetValue(page, out var view))
        {
            return;
        }

        view.Visibility = page.IsOpen ? Visibility.Visible : Visibility.Collapsed;
        if (page.IsOpen)
        {
            MotionSystem.Enter(view);
        }
    }
}
