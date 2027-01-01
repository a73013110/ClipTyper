using DesktopKit.Presentation.ViewModels;
using DesktopKit.UI.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DesktopKit.App.Shell;

/// <summary>
/// The content of every app's main window: title bar, pages and status bar. The app fills in <see cref="HomeBar"/> and
/// <see cref="Actions"/>, and hands the whole to <see cref="ShellChrome.Apply"/>.
/// </summary>
public sealed partial class ShellView : UserControl
{
    public static readonly DependencyProperty ViewModelProperty =
        DependencyProperty.Register(nameof(ViewModel), typeof(IShellViewModel), typeof(ShellView), new PropertyMetadata(null));

    public static readonly DependencyProperty ViewsProperty =
        DependencyProperty.Register(nameof(Views), typeof(PageViews), typeof(ShellView), new PropertyMetadata(null));

    public static readonly DependencyProperty HomeBarProperty =
        DependencyProperty.Register(nameof(HomeBar), typeof(UIElement), typeof(ShellView), new PropertyMetadata(null));

    public static readonly DependencyProperty ActionsProperty =
        DependencyProperty.Register(nameof(Actions), typeof(UIElement), typeof(ShellView), new PropertyMetadata(null));

    public static readonly DependencyProperty StatusToneProperty =
        DependencyProperty.Register(nameof(StatusTone), typeof(Tone), typeof(ShellView), new PropertyMetadata(Tone.Neutral));

    public static readonly DependencyProperty ProgressProperty =
        DependencyProperty.Register(nameof(Progress), typeof(double), typeof(ShellView), new PropertyMetadata(0d));

    public static readonly DependencyProperty ShowsProgressProperty =
        DependencyProperty.Register(nameof(ShowsProgress), typeof(bool), typeof(ShellView), new PropertyMetadata(false));

    public ShellView() => InitializeComponent();

    public IShellViewModel? ViewModel
    {
        get => (IShellViewModel?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    public PageViews? Views
    {
        get => (PageViews?)GetValue(ViewsProperty);
        set => SetValue(ViewsProperty, value);
    }

    /// <summary>Above the home page, while that is open: how to use the app, and what there is to do on the page.</summary>
    public UIElement? HomeBar
    {
        get => (UIElement?)GetValue(HomeBarProperty);
        set => SetValue(HomeBarProperty, value);
    }

    /// <summary>At the end of the status bar.</summary>
    public UIElement? Actions
    {
        get => (UIElement?)GetValue(ActionsProperty);
        set => SetValue(ActionsProperty, value);
    }

    /// <summary>The color of the dot before the status.</summary>
    public Tone StatusTone
    {
        get => (Tone)GetValue(StatusToneProperty);
        set => SetValue(StatusToneProperty, value);
    }

    /// <summary>Of what the app is doing, from 0 to 1, shown while <see cref="ShowsProgress"/>.</summary>
    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    public bool ShowsProgress
    {
        get => (bool)GetValue(ShowsProgressProperty);
        set => SetValue(ShowsProgressProperty, value);
    }

    internal static Visibility ShowsHomeBar(bool isHomeOpen, UIElement? homeBar) =>
        isHomeOpen && homeBar is not null ? Visibility.Visible : Visibility.Collapsed;
}
