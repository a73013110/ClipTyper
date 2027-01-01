<#
.SYNOPSIS
  Opens ClipTyper, drives it through UI Automation and saves screenshots of its pages in the light and dark themes.
  Then checks what only a real desktop can show:
  - typing into Notepad, stopping and resuming it, with the progress overlay never taking the focus;
  - the theme choice, the about page and its links, and starting at sign-in;
  - the notification area: minimizing hides the window there, the icon and a second start bring it back, the icon's menu
    exits, and closing the window exits too.
  Used by CI so a change to the interface can be looked at without running it. Switches the current user's app theme and
  what starts at sign-in while it runs, so run it on a build machine, not on your own desktop.
#>
param(
  [Parameter(Mandatory)] [string] $Exe,
  [Parameter(Mandatory)] [string] $SampleText,
  [Parameter(Mandatory)] [string] $OutDir
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Shot {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [StructLayout(LayoutKind.Sequential)] public struct NOTIFYICONIDENTIFIER { public uint cbSize; public IntPtr hWnd; public uint uID; public Guid guidItem; }
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string className, string windowName);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr hWnd, uint msg, IntPtr wParam, System.Text.StringBuilder lParam);
  [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr hWnd, int x, int y, int width, int height, bool repaint);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint flags, int dx, int dy, uint data, UIntPtr extraInfo);
  [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr hWnd);
  [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
  [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(uint processId);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string className, string windowName);
  [DllImport("shell32.dll")] public static extern int Shell_NotifyIconGetRect(ref NOTIFYICONIDENTIFIER identifier, out RECT rect);
  [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr hWnd, int attribute, out RECT rect, int size);
  [DllImport("user32.dll", CharSet = CharSet.Unicode)]
  public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);
}
'@
[Shot]::SetProcessDPIAware() | Out-Null
New-Item $OutDir -ItemType Directory -Force | Out-Null
$ae = [System.Windows.Automation.AutomationElement]

function Set-AppTheme([bool] $light) {
  $key = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize'
  if (-not (Test-Path $key)) { New-Item $key | Out-Null }
  Set-ItemProperty $key -Name AppsUseLightTheme -Value ([int]$light) -Type DWord
  # Tell running apps, as Settings does.
  $result = [IntPtr]::Zero
  [Shot]::SendMessageTimeout([IntPtr]0xFFFF, 0x001A, [IntPtr]::Zero, 'ImmersiveColorSet', 2, 3000, [ref]$result) | Out-Null
  Start-Sleep -Milliseconds 1500
}

function Save-Window([IntPtr] $hwnd, [string] $name) {
  [Shot]::SetForegroundWindow($hwnd) | Out-Null
  Start-Sleep -Milliseconds 700
  $rect = New-Object Shot+RECT
  [Shot]::DwmGetWindowAttribute($hwnd, 9, [ref]$rect, 16) | Out-Null  # DWMWA_EXTENDED_FRAME_BOUNDS
  Save-Rect $rect.Left $rect.Top $rect.Right $rect.Bottom $name
}

function Save-Rect([int] $left, [int] $top, [int] $right, [int] $bottom, [string] $name) {
  $width = $right - $left; $height = $bottom - $top
  $bitmap = New-Object System.Drawing.Bitmap $width, $height
  $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
  $graphics.CopyFromScreen($left, $top, 0, 0, $bitmap.Size)
  $bitmap.Save((Join-Path $OutDir "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
  $graphics.Dispose(); $bitmap.Dispose()
  Write-Host "Saved $name ($width x $height)"
}

function Wait-Until([scriptblock] $condition, [string] $failure) {
  for ($i = 0; $i -lt 40; $i++) {
    if (& $condition) { return }
    Start-Sleep -Milliseconds 250
  }
  throw $failure
}

function Find-Element($root, [string] $automationId) {
  $condition = New-Object System.Windows.Automation.PropertyCondition($ae::AutomationIdProperty, $automationId)
  for ($i = 0; $i -lt 20; $i++) {
    $element = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    if ($element) { return $element }
    Start-Sleep -Milliseconds 250
  }
  throw "Element '$automationId' not found."
}

function Get-PageToggle($root, [string] $page) {
  return (Find-Element $root "${page}Toggle").GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
}

# Opens a page (Settings or About) with its button in the toolbar, or closes it, which goes back to the editor.
function Set-Page($root, [string] $page, [bool] $open) {
  $toggle = Get-PageToggle $root $page
  if (($toggle.Current.ToggleState -eq 'On') -ne $open) { $toggle.Toggle() }
  Start-Sleep -Milliseconds 600
}

function Set-SettingsScroll($root, [double] $percent) {
  $scroll = (Find-Element $root 'SettingsScroll').GetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern)
  if ($scroll.Current.VerticallyScrollable) { $scroll.SetScrollPercent(-1, $percent) }
  Start-Sleep -Milliseconds 400
}

# What Explorer sends ClipTyper's notification icon (id 1, WM_APP + 1, NOTIFYICON_VERSION_4) for a click or a right-click.
# The icon belongs to ClipTyper's hidden message window (window class ClipTyper.MessageWindow), not to the main window.
$trayMessage = 0x8001
$traySelect = [IntPtr]((1 -shl 16) -bor 0x0400)      # NIN_SELECT
$trayContextMenu = [IntPtr]((1 -shl 16) -bor 0x007B) # WM_CONTEXTMENU

# Posts what Explorer would, and lets ClipTyper take the foreground as Explorer does on a click.
function Send-TrayMessage([IntPtr] $hwnd, [IntPtr] $trayEvent) {
  [Shot]::AllowSetForegroundWindow([uint32]::MaxValue) | Out-Null
  [Shot]::PostMessage($hwnd, $trayMessage, [IntPtr]::Zero, $trayEvent) | Out-Null
}

function Find-TrayMenu([int] $processId) {
  $condition = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition($ae::ProcessIdProperty, $processId)),
    (New-Object System.Windows.Automation.PropertyCondition($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::Menu)))
  for ($i = 0; $i -lt 20; $i++) {
    $menu = $ae::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
    if ($menu) { return $menu }
    Start-Sleep -Milliseconds 250
  }
  $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
  Save-Rect $screen.Left $screen.Top $screen.Right $screen.Bottom 'failure-screen'
  throw 'The notification icon did not open its menu.'
}

function Save-TrayMenu([int] $processId, [IntPtr] $hwnd, [string] $name) {
  Send-TrayMessage $hwnd $trayContextMenu
  $menu = Find-TrayMenu $processId
  Start-Sleep -Milliseconds 1500 # Past the menu's fade-in.
  $bounds = $menu.Current.BoundingRectangle
  Save-Rect ([int]$bounds.Left - 12) ([int]$bounds.Top - 12) ([int]$bounds.Right + 12) ([int]$bounds.Bottom + 12) $name
  return $menu
}

function Invoke-MenuItem($menu, [string] $automationId) {
  (Find-Element $menu $automationId).GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
}

function Get-TrayIconRect([IntPtr] $hwnd) {
  $identifier = New-Object Shot+NOTIFYICONIDENTIFIER
  $identifier.cbSize = [Runtime.InteropServices.Marshal]::SizeOf($identifier)
  $identifier.hWnd = $hwnd
  $identifier.uID = 1
  $rect = New-Object Shot+RECT
  $result = [Shot]::Shell_NotifyIconGetRect([ref]$identifier, [ref]$rect)
  if ($result -ne 0) { throw ('Explorer does not show the notification icon (0x{0:X8}).' -f $result) }
  return $rect
}

function Get-TrayWindow {
  $tray = [Shot]::FindWindow('ClipTyper.MessageWindow', [NullString]::Value) # $null would arrive as ''
  if ($tray -eq [IntPtr]::Zero) { throw 'ClipTyper has no message window for its notification icon.' }
  return $tray
}

function Test-Tray($process, [IntPtr] $hwnd, $root) {
  $window = $root.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern)
  $tray = Get-TrayWindow
  $isShown = { [Shot]::IsWindowVisible($hwnd) -and -not [Shot]::IsIconic($hwnd) }

  # Minimizing hides the window in the notification area; ClipTyper keeps running.
  $window.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
  Wait-Until { -not [Shot]::IsWindowVisible($hwnd) } 'Minimizing did not hide the window in the notification area.'
  if ($process.HasExited) { throw 'ClipTyper exited when minimized.' }

  # Explorer has the icon. Windows 11 puts a new icon under "Show hidden icons", so open that to take its picture.
  Get-TrayIconRect $tray | Out-Null
  $hiddenIcons = $ae::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($ae::NameProperty, 'Show Hidden Icons')))
  if ($hiddenIcons) {
    $hiddenIcons.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Seconds 2
  }
  $iconRect = Get-TrayIconRect $tray
  Write-Host "Notification icon at $($iconRect.Left),$($iconRect.Top)-$($iconRect.Right),$($iconRect.Bottom)"
  Save-Rect ($iconRect.Left - 64) ($iconRect.Top - 32) ($iconRect.Right + 64) ($iconRect.Bottom + 32) 'tray-icon'
  if ($hiddenIcons) { $hiddenIcons.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke() }

  # Starting ClipTyper again brings the running copy forward, and the new copy exits.
  $second = Start-Process $Exe -PassThru
  Wait-Until { $second.HasExited } 'A second ClipTyper kept running.'
  Wait-Until $isShown 'Starting ClipTyper again did not show the running window.'

  # A click on the icon shows the window again.
  $window.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
  Wait-Until { -not [Shot]::IsWindowVisible($hwnd) } 'Minimizing again did not hide the window.'
  Send-TrayMessage $tray $traySelect
  Wait-Until $isShown 'Clicking the notification icon did not show the window.'

  # The icon's menu in both themes: 開啟 shows the window, 結束 exits.
  $window.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
  Wait-Until { -not [Shot]::IsWindowVisible($hwnd) } 'Minimizing a third time did not hide the window.'
  $menu = Save-TrayMenu $process.Id $tray 'dark-5-tray-menu'
  Invoke-MenuItem $menu 'TrayOpen'
  Wait-Until $isShown 'The menu item 開啟 ClipTyper did not show the window.'
  Set-AppTheme $true
  $menu = Save-TrayMenu $process.Id $tray 'light-5-tray-menu'
  Invoke-MenuItem $menu 'TrayExit'
  Wait-Until { $process.HasExited } 'The menu item 結束 did not exit ClipTyper.'
  Write-Host 'Notification area checks passed.'
}

# What Windows sends ClipTyper's message window when a global hotkey is pressed. Hotkey 1 types the clipboard; 2 resumes,
# and exists only while there is something to resume.
function Send-Hotkey([int] $id) {
  [Shot]::PostMessage((Get-TrayWindow), 0x0312, [IntPtr]$id, [IntPtr]::Zero) | Out-Null
}

# The overlay, or an element in it; nothing while it is not shown.
function Find-Overlay([int] $processId, [string] $automationId) {
  $condition = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition($ae::ProcessIdProperty, $processId)),
    (New-Object System.Windows.Automation.PropertyCondition($ae::AutomationIdProperty, 'ProgressOverlay')))
  $overlay = $ae::RootElement.FindFirst([System.Windows.Automation.TreeScope]::Children, $condition)
  if (-not $overlay -or -not $automationId) { return $overlay }
  return $overlay.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($ae::AutomationIdProperty, $automationId)))
}

function Save-Overlay([int] $processId, [string] $name) {
  Start-Sleep -Milliseconds 400 # Past the fade-in.
  $bounds = (Find-Overlay $processId).Current.BoundingRectangle
  Save-Rect $bounds.Left $bounds.Top $bounds.Right $bounds.Bottom $name

  # Everything it shows lies within it, and it lies within the work area.
  $screen = [System.Windows.Forms.Screen]::FromPoint((New-Object System.Drawing.Point ([int]$bounds.Left), ([int]$bounds.Top))).WorkingArea
  if (-not $screen.Contains([System.Drawing.Rectangle]::FromLTRB($bounds.Left, $bounds.Top, $bounds.Right, $bounds.Bottom))) {
    throw "The overlay ($bounds) leaves the work area ($screen)."
  }
  foreach ($id in 'OverlayHeadline', 'OverlayDetail', 'OverlayResume', 'OverlayDismiss') {
    $element = Find-Overlay $processId $id
    if ($element) {
      Write-Host "  $id '$($element.Current.Name)' $($element.Current.BoundingRectangle)"
      if (-not $bounds.Contains($element.Current.BoundingRectangle)) { throw "$id does not fit in the overlay ($bounds)." }
    }
  }
}

function Set-WindowState($window, [string] $state) {
  $window.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState($state)
}

# The edit control of Notepad: a direct child in the classic one, one level deeper in the one from the Store.
function Get-Editor([IntPtr] $notepad) {
  $none = [IntPtr]::Zero
  $parent = [Shot]::FindWindowEx($notepad, $none, 'NotepadTextBox', [NullString]::Value)
  $edit = if ($parent -ne $none) { [Shot]::FindWindowEx($parent, $none, 'RichEditD2DPT', [NullString]::Value) }
    else { [Shot]::FindWindowEx($notepad, $none, 'Edit', [NullString]::Value) }
  if ($edit -eq $none) { throw 'Notepad has no edit control that this script knows.' }
  return $edit
}

function Get-EditorText([IntPtr] $notepad) {
  $text = New-Object System.Text.StringBuilder 65536
  [Shot]::SendMessage((Get-Editor $notepad), 0x000D, [IntPtr]$text.Capacity, $text) | Out-Null # WM_GETTEXT
  return $text.ToString() -replace "`r`n?", "`n"
}

# A click of the real mouse pointer. ClipTyper ignores it while typing, as it does all input made by programs.
function Send-Click([double] $x, [double] $y) {
  [Shot]::SetCursorPos([int]$x, [int]$y) | Out-Null
  [Shot]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero) # MOUSEEVENTF_LEFTDOWN
  [Shot]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero) # MOUSEEVENTF_LEFTUP
}

# Opens Notepad with an empty file, in the left or right half of the screen.
function Start-Notepad([string] $name, [switch] $Right) {
  $file = Join-Path ([IO.Path]::GetTempPath()) "$name.txt"
  Set-Content $file '' -NoNewline
  $notepad = Start-Process notepad.exe $file -PassThru
  Wait-Until { $notepad.Refresh(); $notepad.MainWindowHandle -ne [IntPtr]::Zero } 'Notepad did not open.'
  $area = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
  $width = [int]($area.Width / 2)
  $left = $area.Left + $(if ($Right) { $width } else { 0 })
  [Shot]::MoveWindow($notepad.MainWindowHandle, $left, $area.Top, $width, $area.Height, $true) | Out-Null
  return $notepad
}

# Brings a window forward with a click on its title bar, as Windows lets no background program do it otherwise.
function Select-Window([IntPtr] $hwnd) {
  $rect = New-Object Shot+RECT
  [Shot]::DwmGetWindowAttribute($hwnd, 9, [ref]$rect, 16) | Out-Null # DWMWA_EXTENDED_FRAME_BOUNDS
  Send-Click ($rect.Left + ($rect.Right - $rect.Left) * 0.6) ($rect.Top + 12)
  Wait-Until { [Shot]::GetForegroundWindow() -eq $hwnd } 'A window did not come to the foreground.'
}

# Waits until typing has stopped; returns how many characters the overlay says were typed. It must also tell the user to
# check the last one.
function Wait-Stopped([int] $processId) {
  Wait-Until { Find-Overlay $processId 'OverlayResume' } 'The overlay does not offer to resume.'
  $detail = (Find-Overlay $processId 'OverlayDetail').Current.Name
  if ($detail -notmatch '([\d,]+)/[\d,]+') { throw "The overlay does not say how far typing got: '$detail'." }
  $typed = [int]($Matches[1] -replace ',', '')
  if ($detail -notmatch '請確認最後一個字') { throw "The overlay does not say to check the last character: '$detail'." }
  return $typed
}

function Assert-Received([string] $received, [string] $expected, [string] $when) {
  if ($received -ceq $expected) { return }
  $at = 0; while ($at -lt $expected.Length -and $at -lt $received.Length -and $expected[$at] -ceq $received[$at]) { $at++ }
  $from = [Math]::Max(0, $at - 20)
  throw "$when, Notepad has $($received.Length) characters instead of $($expected.Length); they differ from character $at on: '$($received.Substring($from, [Math]::Min(40, $received.Length - $from)))'."
}

# Does at a stop what the overlay tells the user to. Input waits in the target's queue and is dropped there when the focus
# goes before the target gets to it, which no sender can see. So Notepad must have exactly what the overlay counts, or lack
# only the last character, which is then put in by hand. Returns how many were lacking.
function Repair-LastCharacter([IntPtr] $notepad, [string] $expected, [string] $when) {
  $received = Get-EditorText $notepad
  if ($received -cne $expected.Substring(0, $expected.Length - 1)) {
    Assert-Received $received $expected $when
    return 0
  }
  $last = $expected.Substring($expected.Length - 1) -replace "`n", "`r`n"
  $result = [IntPtr]::Zero
  [Shot]::SendMessageTimeout((Get-Editor $notepad), 0x00C2, [IntPtr]1, $last, 2, 3000, [ref]$result) | Out-Null # EM_REPLACESEL
  Assert-Received (Get-EditorText $notepad) $expected "$when, with the last character put in,"
  return 1
}

# Types a text into Notepad. Several times another window is clicked in the middle, which stops typing; it is resumed
# with a real click on the overlay or with the hotkey. In the end Notepad must have the whole text, and it must keep the
# focus while the overlay is on show.
function Test-Resume($process, [string] $theme, [switch] $Click) {
  $text = (1..30 | ForEach-Object { "Line $_, 第 $_ 行：SELECT a.Id FROM T;" }) -join "`n"
  Set-Clipboard -Value $text
  $other = Start-Notepad "other-$theme"
  $notepad = Start-Notepad "cliptyper-$theme" -Right
  $target = $notepad.MainWindowHandle
  $hasFocus = { [Shot]::GetForegroundWindow() -eq $target }

  try {
    Select-Window $target
    Send-Hotkey 1
    Start-Sleep -Seconds 4
    Save-Overlay $process.Id "$theme-6-overlay-typing"
    if (-not (& $hasFocus)) { throw 'The overlay took the focus while typing.' }

    $stops = 12
    $lacking = 0
    for ($stop = 1; $stop -le $stops; $stop++) {
      Select-Window $other.MainWindowHandle
      $typed = Wait-Stopped $process.Id
      Select-Window $target
      if ($typed -ge $text.Length) { throw "Typing was done before stop $stop." }
      $lacking += Repair-LastCharacter $target $text.Substring(0, $typed) "At stop $stop"
      if ($stop -eq 1) { Save-Overlay $process.Id "$theme-7-overlay-stopped" }

      if ($Click) {
        $button = (Find-Overlay $process.Id 'OverlayResume').Current.BoundingRectangle
        Send-Click ($button.Left + $button.Width / 2) ($button.Top + $button.Height / 2)
      }
      else {
        Send-Hotkey 2
      }
      Start-Sleep -Milliseconds (700 + 7 * $stop) # Long enough to type on, and at another point of the pace each time.
      if (-not (& $hasFocus)) { throw 'Resuming took the focus away from Notepad.' }
    }

    for ($i = 0; $i -lt 80 -and (Get-EditorText $target) -cne $text; $i++) { Start-Sleep -Milliseconds 500 }
    Assert-Received (Get-EditorText $target) $text 'After resuming'
    Save-Overlay $process.Id "$theme-8-overlay-done"
    Wait-Until { -not (Find-Overlay $process.Id) } 'The overlay did not close after typing was done.'
    Write-Host "Resuming ($theme) passed: $($text.Length) characters, stopped $stops times, $lacking of them lacking the last character."

    Test-MinimizedTarget $process $target $text
  }
  catch {
    $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    Save-Rect $screen.Left $screen.Top $screen.Right $screen.Bottom "failure-resume-$theme"
    throw
  }
  finally {
    Stop-Process $notepad, $other -ErrorAction SilentlyContinue
  }
}

# Minimizing the target stops typing too, and closing the overlay then gives the rest up. Types behind $before, which the
# target already has.
function Test-MinimizedTarget($process, [IntPtr] $target, [string] $before) {
  $window = $ae::FromHandle($target)
  Send-Hotkey 1
  Start-Sleep -Seconds 2
  Set-WindowState $window 'Minimized'
  $typed = Wait-Stopped $process.Id
  Set-WindowState $window 'Normal'
  $lacking = Repair-LastCharacter $target ($before + $before.Substring(0, $typed)) 'After minimizing'
  (Find-Overlay $process.Id 'OverlayDismiss').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
  Wait-Until { -not (Find-Overlay $process.Id) } 'Closing the overlay did not close it.'
  Write-Host "  Minimizing the target: $typed typed, $lacking lacking."
}

# The about page takes the place of the settings page, shows the version the build gave the exe, and fits in the window.
# Leaves the editor open.
function Test-About([IntPtr] $hwnd, $root, [string] $theme) {
  Set-Page $root 'Settings' $true
  Set-Page $root 'About' $true
  if ((Get-PageToggle $root 'Settings').Current.ToggleState -ne 'Off') { throw 'Opening the about page left the settings page open.' }

  $version = (Find-Element $root 'Version').Current.Name
  $stamped = (Get-Item $Exe).VersionInfo.ProductVersion -replace '\+.*$', ''
  if ($version -cne $stamped) { throw "The about page shows version '$version', but the exe has '$stamped'." }
  $bounds = $root.Current.BoundingRectangle
  foreach ($id in 'Version', 'OpenRepository', 'OpenLicense') {
    $element = (Find-Element $root $id).Current
    Write-Host "  $id '$($element.Name)' $($element.BoundingRectangle)"
    if (-not $bounds.Contains($element.BoundingRectangle)) { throw "$id does not fit in the window ($bounds)." }
  }

  Save-Window $hwnd "$theme-9-about"
  Set-Page $root 'About' $false
  Find-Element $root 'Editor' | Out-Null
}

# The about page's links start the browser, which the status line would deny.
function Test-Links($root) {
  Set-Page $root 'About' $true
  foreach ($id in 'OpenRepository', 'OpenLicense') {
    (Find-Element $root $id).GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
    Start-Sleep -Seconds 2
    $status = (Find-Element $root 'Status').Current.Name
    if ($status -match '無法開啟瀏覽器') { throw "$id did not open: '$status'." }
  }
  Write-Host 'The links of the about page open.'
}

# The app is set to dark while Windows stays light, and back to following Windows.
function Test-ThemeChoice([IntPtr] $hwnd, $root) {
  Set-Page $root 'Settings' $true
  Set-SettingsScroll $root 0
  $choices = (Find-Element $root 'ThemeChoice').FindAll([System.Windows.Automation.TreeScope]::Children,
    [System.Windows.Automation.Condition]::TrueCondition)
  $choices[2].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
  Save-Window $hwnd 'dark-app-in-light-windows'
  $choices[0].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
  Set-Page $root 'Settings' $false
}

function Get-LoginCommand {
  return [Microsoft.Win32.Registry]::GetValue('HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run', 'ClipTyper', $null)
}

function Switch-StartsAtLogin($root) {
  Set-Page $root 'Settings' $true
  (Find-Element $root 'StartsAtLogin').GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle()
  Set-Page $root 'Settings' $false
}

# Turns starting at sign-in on, starts ClipTyper with the command Windows would run, and turns it off again there.
# Returns that process, whose window is shown by then.
function Test-LoginStart($process, $root) {
  if (Get-LoginCommand) { throw 'Starting at sign-in is on by default.' }
  Switch-StartsAtLogin $root
  $command = Get-LoginCommand
  if ($command -notmatch '^"(?<exe>.+)" (?<arguments>.+)$') { throw "Unexpected sign-in command '$command'." }
  $program = $Matches.exe; $arguments = $Matches.arguments
  $root.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
  Wait-Until { $process.HasExited } 'Closing the window did not exit ClipTyper.'

  $started = Start-Process $program $arguments -PassThru
  $hasWindow = { $started.Refresh(); $started.MainWindowHandle -ne [IntPtr]::Zero }
  Wait-Until { [Shot]::FindWindow('ClipTyper.MessageWindow', [NullString]::Value) -ne [IntPtr]::Zero } 'ClipTyper did not start in the background.'
  Start-Sleep -Seconds 3
  if (& $hasWindow) { throw 'Starting at sign-in opened a window.' }
  Get-TrayIconRect (Get-TrayWindow) | Out-Null

  # Another start of that kind leaves it alone; a start by the user shows the window.
  $second = Start-Process $program $arguments -PassThru
  Wait-Until { $second.HasExited } 'A second ClipTyper kept running.'
  Start-Sleep -Seconds 1
  if (& $hasWindow) { throw 'A second start at sign-in opened the window.' }
  Start-Process $program
  Wait-Until $hasWindow 'Starting ClipTyper did not show the window of the one in the background.'
  Start-Sleep -Seconds 1
  Switch-StartsAtLogin ($ae::FromHandle($started.MainWindowHandle))
  if (Get-LoginCommand) { throw 'Turning off starting at sign-in left its entry.' }
  Write-Host "Starting at sign-in passed: $command"
  return $started
}

function Start-ClipTyper {
  $started = Start-Process $Exe -PassThru
  $deadline = (Get-Date).AddSeconds(60)
  while ($started.MainWindowHandle -eq [IntPtr]::Zero) {
    if ((Get-Date) -gt $deadline -or $started.HasExited) { throw 'ClipTyper did not open its window.' }
    Start-Sleep -Milliseconds 300
    $started.Refresh()
  }
  Start-Sleep -Seconds 2
  return $started
}

Set-AppTheme $true
Set-Clipboard -Value (Get-Content $SampleText -Raw)

$process = Start-ClipTyper
$hwnd = $process.MainWindowHandle
$root = $ae::FromHandle($hwnd)

try {
  Save-Window $hwnd 'light-1-empty'
  (Find-Element $root 'LoadClipboardButton').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
  Start-Sleep -Seconds 1
  Save-Window $hwnd 'light-2-editor'
  Set-Page $root 'Settings' $true
  Save-Window $hwnd 'light-3-settings'
  Set-SettingsScroll $root 100
  Save-Window $hwnd 'light-4-settings-end'
  Test-About $hwnd $root 'light'
  Test-ThemeChoice $hwnd $root
  Test-Resume $process 'light' -Click
  Set-Page $root 'Settings' $true
  Set-SettingsScroll $root 100

  # Switch while the app runs, to check that it follows the Windows theme live.
  Set-AppTheme $false
  Save-Window $hwnd 'dark-4-settings-end'
  Set-SettingsScroll $root 0
  Save-Window $hwnd 'dark-3-settings'
  Set-Page $root 'Settings' $false
  Save-Window $hwnd 'dark-2-editor'
  Test-About $hwnd $root 'dark'
  Test-Resume $process 'dark'

  $process = Test-LoginStart $process $root
  $hwnd = $process.MainWindowHandle
  $root = $ae::FromHandle($hwnd)

  Test-Tray $process $hwnd $root

  # Last, as the browser comes in front of everything else. Then the window's close button exits rather than hiding in the
  # notification area.
  $process = Start-ClipTyper
  $root = $ae::FromHandle($process.MainWindowHandle)
  Test-Links $root
  $root.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
  Wait-Until { $process.HasExited } 'Closing the window did not exit ClipTyper.'
  Write-Host 'Closing the window exits.'
}
finally {
  if (-not $process.HasExited) {
    $process.CloseMainWindow() | Out-Null
    if (-not $process.WaitForExit(10000)) { $process.Kill() }
  }
  Set-AppTheme $true
}
