using System.Windows;

namespace DesktopKit.UI.Motion;

/// <summary>
/// Goes from one visual state of a control template to the next without its transitions while the user has turned animation
/// effects off. Every template with transitions names it as its <c>VisualStateManager.CustomVisualStateManager</c>.
/// </summary>
public sealed class MotionStateManager : VisualStateManager
{
    protected override bool GoToStateCore(
        FrameworkElement control,
        FrameworkElement stateGroupsRoot,
        string stateName,
        VisualStateGroup? group,
        VisualState? state,
        bool useTransitions) =>
        // Controls name every state they know; WPF passes those the template leaves out as null, which the base refuses.
        state is not null && base.GoToStateCore(control, stateGroupsRoot, stateName, group, state, useTransitions && MotionSystem.IsEnabled);
}
