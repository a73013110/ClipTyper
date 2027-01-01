using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace DesktopKit.Presentation.ViewModels;

/// <summary>
/// A page of the main window, which says itself how the window offers it. Opening one closes the page that was open, and
/// closing it goes back to the first page; <see cref="PageNavigator"/> sees to that.
/// </summary>
public abstract partial class PageViewModel : ObservableObject
{
    /// <summary>Names the page for tests and tools, e.g. <c>Settings</c>; never shown.</summary>
    public abstract string Id { get; }

    /// <summary>What the page is called, on its button and as its heading.</summary>
    public abstract string Title { get; }

    /// <summary>The icon on its button, from <see cref="Resources.Glyphs"/>.</summary>
    public abstract string Icon { get; }

    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>Called just before the page is shown.</summary>
    protected virtual void OnOpening()
    {
    }

    /// <summary>Goes back to the first page.</summary>
    [RelayCommand]
    private void Close() => IsOpen = false;

    partial void OnIsOpenChanged(bool value)
    {
        if (value)
        {
            OnOpening();
        }
    }
}
