using DesktopKit.Windows.Native;

namespace DesktopKit.Windows.Desktop;

/// <summary>The icons Windows has for menu items, which it draws in the colors of the menu, as in the menu of a window's title bar.</summary>
public enum PopupMenuIcon
{
    None = 0,

    /// <summary>HBMMENU_POPUP_CLOSE.</summary>
    Close = 8,

    /// <summary>HBMMENU_POPUP_RESTORE.</summary>
    Restore = 9,
}

/// <summary>One item of a <see cref="PopupMenu"/>.</summary>
/// <param name="Text">What the item says.</param>
/// <param name="Chosen">What choosing it does.</param>
/// <param name="Icon">Shown before the text.</param>
/// <param name="IsDefault">Shown in bold: what clicking the icon does, as Windows menus show it.</param>
public sealed record PopupMenuItem(string Text, Action Chosen, PopupMenuIcon Icon = PopupMenuIcon.None, bool IsDefault = false);

/// <summary>
/// The menu of a notification-area icon, as Windows draws menus itself: at the pointer, closed by a click elsewhere or Esc,
/// in the light or dark look the app asks for. It is what Windows shows for the icons of its own programs, with the same
/// rounded corners and shadow on Windows 11.
/// </summary>
public static unsafe class PopupMenu
{
    /// <summary>Windows 10 1903, the first that draws menus dark for a program that asks.</summary>
    private const int FirstBuildWithDarkMenus = 18362;

    /// <summary>
    /// Shows the menu and waits until it closes; then runs what the chosen item does, if one was chosen.
    /// </summary>
    /// <param name="owner">Gets the menu's messages, on its thread.</param>
    /// <param name="items">The items; <see langword="null"/> draws a line between the items around it.</param>
    /// <param name="darkMode">Draws the menu dark.</param>
    public static void Show(MessageWindow owner, IReadOnlyList<PopupMenuItem?> items, bool darkMode)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(items);
        var menu = NativeMethods.CreatePopupMenu();
        if (menu == 0)
        {
            throw new System.ComponentModel.Win32Exception();
        }

        try
        {
            for (var i = 0; i < items.Count; i++)
            {
                var id = (uint)(i + 1); // 0 is what choosing nothing returns.
                if (items[i] is { } item)
                {
                    _ = NativeMethods.AppendMenu(menu, NativeMethods.MF_STRING, id, item.Text);
                    var info = new MENUITEMINFOW { cbSize = (uint)sizeof(MENUITEMINFOW), fMask = NativeMethods.MIIM_BITMAP, hbmpItem = (nint)item.Icon };
                    _ = NativeMethods.SetMenuItemInfo(menu, id, false, &info);
                    if (item.IsDefault)
                    {
                        _ = NativeMethods.SetMenuDefaultItem(menu, id, 0);
                    }
                }
                else
                {
                    _ = NativeMethods.AppendMenu(menu, NativeMethods.MF_SEPARATOR, 0, null);
                }
            }

            UseDarkMenus(owner.Handle, darkMode);
            _ = NativeMethods.GetCursorPos(out var point);

            // The menu closes when focus leaves it only if its program owns the foreground window.
            owner.Activate();
            var chosen = NativeMethods.TrackPopupMenuEx(
                menu,
                NativeMethods.TPM_RETURNCMD | NativeMethods.TPM_NONOTIFY | NativeMethods.TPM_RIGHTBUTTON | NativeMethods.TPM_BOTTOMALIGN,
                point.X,
                point.Y,
                owner.Handle,
                0);

            // As Windows asks, so that the next click on the icon opens the menu again at once.
            _ = NativeMethods.PostMessage(owner.Handle, NativeMethods.WM_NULL, 0, 0);
            if (chosen > 0 && items[chosen - 1] is { } choice)
            {
                choice.Chosen();
            }
        }
        finally
        {
            _ = NativeMethods.DestroyMenu(menu);
        }
    }

    /// <summary>
    /// Windows has no documented way for a program to have its menus drawn dark. Functions of uxtheme.dll that it exports by
    /// number only have done it since Windows 10 1903: SetPreferredAppMode (135) with RefreshImmersiveColorPolicyState (104),
    /// AllowDarkModeForWindow (133) for the menu's owner, and FlushMenuThemes (136). Where they are missing, the menu stays
    /// light.
    /// </summary>
    private static void UseDarkMenus(nint owner, bool darkMode)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, FirstBuildWithDarkMenus))
        {
            return;
        }

        var uxTheme = NativeMethods.LoadLibraryEx("uxtheme.dll", 0, NativeMethods.LOAD_LIBRARY_SEARCH_SYSTEM32);
        if (uxTheme == 0)
        {
            return;
        }

        var refreshPolicy = (delegate* unmanaged[Stdcall]<void>)NativeMethods.GetProcAddress(uxTheme, 104);
        var allowForWindow = (delegate* unmanaged[Stdcall]<nint, int, int>)NativeMethods.GetProcAddress(uxTheme, 133);
        var setPreferredAppMode = (delegate* unmanaged[Stdcall]<int, int>)NativeMethods.GetProcAddress(uxTheme, 135);
        var flushMenuThemes = (delegate* unmanaged[Stdcall]<void>)NativeMethods.GetProcAddress(uxTheme, 136);
        if (refreshPolicy == null || allowForWindow == null || setPreferredAppMode == null || flushMenuThemes == null)
        {
            return;
        }

        const int ForceDark = 2;
        const int ForceLight = 3;
        _ = setPreferredAppMode(darkMode ? ForceDark : ForceLight);
        refreshPolicy();
        _ = allowForWindow(owner, darkMode ? 1 : 0);
        flushMenuThemes();
    }
}
