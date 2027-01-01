using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using DesktopKit.Testing.Wpf;
using DesktopKit.UI.Theming;

namespace DesktopKit.UI.Tests;

public sealed class StyleTests
{
    /// <summary>
    /// XAML is only checked when it is used: a resource that is missing or an animation whose target does not exist fails
    /// at run time. So this uses every style of the design system, and sends its control through every visual state.
    /// </summary>
    [Fact]
    public void Every_style_works_in_every_state_and_theme() => WpfThread.Run(() =>
    {
        var resources = new ResourceDictionary
        {
            MergedDictionaries =
            {
                new ResourceDictionary { Source = new Uri("pack://application:,,,/DesktopKit.UI;component/Themes/DesignSystem.xaml") },
            },
        };
        var themes = new ThemeManager(resources);
        var host = new Grid { Resources = resources };
        var styles = Styles(resources).ToList();
        Assert.NotEmpty(styles);

        foreach (var theme in Enum.GetValues<AppTheme>())
        {
            themes.RequestedTheme = theme;
            foreach (var style in styles)
            {
                var element = (FrameworkElement)Activator.CreateInstance(style.TargetType)!;
                element.Style = style;
                if (element is not Window and not ToolTip and not ContextMenu)
                {
                    host.Children.Add(element);
                }

                element.Measure(new Size(400, 400));
                element.Arrange(new Rect(element.DesiredSize));
                GoThroughStates(element);
                host.Children.Clear();
            }
        }
    });

    private static IEnumerable<Style> Styles(ResourceDictionary resources) =>
        resources.MergedDictionaries.SelectMany(Styles)
            .Concat(resources.Cast<DictionaryEntry>().Select(entry => entry.Value).OfType<Style>())
            .Where(style => style.TargetType.IsAssignableTo(typeof(FrameworkElement)) && style.TargetType.GetConstructor([]) is not null);

    private static void GoThroughStates(FrameworkElement element)
    {
        if (VisualTreeHelper.GetChildrenCount(element) == 0 || VisualTreeHelper.GetChild(element, 0) is not FrameworkElement root)
        {
            return;
        }

        foreach (VisualStateGroup group in VisualStateManager.GetVisualStateGroups(root) ?? Array.Empty<VisualStateGroup>())
        {
            foreach (VisualState state in group.States)
            {
                Assert.True(VisualStateManager.GoToElementState(root, state.Name, useTransitions: true), state.Name);
                WpfThread.Settle();
            }
        }
    }
}
