using CommunityToolkit.Mvvm.ComponentModel;

namespace ClipTyper.Presentation.ViewModels;

/// <summary>
/// A page of the main window. Opening one closes the page that was open and closing it goes back to the editor;
/// <see cref="ShellViewModel"/> sees to that.
/// </summary>
public abstract partial class PageViewModel : ObservableObject
{
    [ObservableProperty]
    public partial bool IsOpen { get; set; }

    /// <summary>Called just before the page is shown.</summary>
    protected virtual void OnOpening()
    {
    }

    partial void OnIsOpenChanged(bool value)
    {
        if (value)
        {
            OnOpening();
        }
    }
}
