using System.ComponentModel;
using DesktopKit.Presentation.Resources;
using DesktopKit.Presentation.ViewModels;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;

namespace DesktopKit.App.Shell;

/// <summary>
/// A button for each page but home, showing the page's icon, filled while the page is open. Pressed, it opens its page; pressed
/// again, it goes back to the home page. Tools find a page's button by its automation id, the page's id and <c>Toggle</c>, such
/// as <c>SettingsToggle</c>.
/// </summary>
public sealed partial class PageToolbar : StackPanel
{
    public static readonly DependencyProperty NavigatorProperty =
        DependencyProperty.Register(nameof(Navigator), typeof(PageNavigator), typeof(PageToolbar), new PropertyMetadata(null, OnChanged));

    public static readonly DependencyProperty ButtonStyleProperty =
        DependencyProperty.Register(nameof(ButtonStyle), typeof(Style), typeof(PageToolbar), new PropertyMetadata(null, OnChanged));

    private readonly Dictionary<PageViewModel, ToggleButton> _buttons = [];

    public PageToolbar()
    {
        Orientation = Orientation.Horizontal;
        Spacing = 4;
    }

    public PageNavigator? Navigator
    {
        get => (PageNavigator?)GetValue(NavigatorProperty);
        set => SetValue(NavigatorProperty, value);
    }

    public Style? ButtonStyle
    {
        get => (Style?)GetValue(ButtonStyleProperty);
        set => SetValue(ButtonStyleProperty, value);
    }

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((PageToolbar)d).Build();

    private void Build()
    {
        foreach (var page in _buttons.Keys)
        {
            page.PropertyChanged -= OnPagePropertyChanged;
        }

        Children.Clear();
        _buttons.Clear();
        foreach (var page in Navigator?.Others ?? [])
        {
            var button = new ToggleButton
            {
                Content = new FontIcon { Glyph = IconOf(page), FontSize = 16 },
                IsChecked = page.IsOpen,
                MinWidth = 40,
                MinHeight = 36,
                Style = ButtonStyle,
            };
            AutomationProperties.SetAutomationId(button, $"{page.Id}Toggle");
            AutomationProperties.SetName(button, page.Title);
            ToolTipService.SetToolTip(button, page.Title);
            button.Checked += (_, _) => page.IsOpen = true;
            button.Unchecked += (_, _) => page.IsOpen = false;
            page.PropertyChanged += OnPagePropertyChanged;
            Children.Add(button);
            _buttons.Add(page, button);
        }
    }

    private static string IconOf(PageViewModel page) => page.IsOpen ? Glyphs.Filled(page.Icon) : page.Icon;

    private void OnPagePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PageViewModel.IsOpen) && sender is PageViewModel page && _buttons.TryGetValue(page, out var button))
        {
            button.IsChecked = page.IsOpen;
            ((FontIcon)button.Content).Glyph = IconOf(page);
        }
    }
}
