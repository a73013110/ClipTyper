<#
  What the desktop checks of every app share: driving the app through UI Automation as a user would, screenshots, and the
  checks of what DesktopKit gives each app:
  - the theme choice, the about page and its links, and starting at sign-in;
  - the notification area: minimizing hides the window there, the icon and a second start bring it back, the icon's menu
    exits, and closing the window exits too.
  It switches the current user's app theme and what starts at sign-in, so use it on a build machine, not on your own desktop.
#>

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
$ae = [System.Windows.Automation.AutomationElement]

# The app under test, set by Start-DesktopTest. Its name is that of the exe and of what it leaves in Windows.
$script:Exe = $null
$script:Name = $null
$script:OutDir = $null

function Start-DesktopTest([string] $Exe, [string] $OutDir) {
  $script:Exe = (Get-Item $Exe).FullName
  $script:Name = (Get-Item $Exe).BaseName
  $script:OutDir = (New-Item $OutDir -ItemType Directory -Force).FullName
}

# Starts the app; returns its process once the window is there.
function Start-App {
  $started = Start-Process $Exe -PassThru
  $deadline = (Get-Date).AddSeconds(60)
  while ($started.MainWindowHandle -eq [IntPtr]::Zero) {
    if ((Get-Date) -gt $deadline -or $started.HasExited) { throw "$Name did not open its window." }
    Start-Sleep -Milliseconds 300
    $started.Refresh()
  }
  Start-Sleep -Seconds 2
  return $started
}

# The window of a process for UI Automation.
function Get-Root($process) {
  return $ae::FromHandle($process.MainWindowHandle)
}

# The app's log, which exists once something was worth writing down.
function Get-AppLog {
  return Get-Content (Join-Path $env:LOCALAPPDATA "$Name/logs/app.log") -ErrorAction SilentlyContinue
}

# Ends the app if it still runs, as after a failed check, and puts the theme back. Shows the log, which may say what failed.
function Stop-DesktopTest($process) {
  if ($process -and -not $process.HasExited) {
    $process.CloseMainWindow() | Out-Null
    if (-not $process.WaitForExit(10000)) { $process.Kill() }
  }
  Set-AppTheme $true
  Get-AppLog | ForEach-Object { Write-Host "  log: $_" }
}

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

# What is behind the window's content, between its left edge and the cards: Windows' backdrop material or the palette's
# color. A backdrop that Windows does not draw would leave it black, in either theme.
function Test-WindowColor([IntPtr] $hwnd, [bool] $light) {
  $rect = New-Object Shot+RECT
  [Shot]::DwmGetWindowAttribute($hwnd, 9, [ref]$rect, 16) | Out-Null
  $bitmap = New-Object System.Drawing.Bitmap 1, 1
  $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
  $graphics.CopyFromScreen($rect.Left + 12, [int](($rect.Top + $rect.Bottom) / 2), 0, 0, $bitmap.Size)
  $color = $bitmap.GetPixel(0, 0)
  $graphics.Dispose(); $bitmap.Dispose()
  $darkest, $lightest = if ($light) { 225, 255 } else { 20, 52 }
  Write-Host "Window color: $($color.R), $($color.G), $($color.B)"
  foreach ($channel in $color.R, $color.G, $color.B) {
    if ($channel -lt $darkest -or $channel -gt $lightest) { throw "The window's background does not fit the theme." }
  }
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

# Opens a page (Settings or About) with its button in the toolbar, or closes it, which goes back to the home page.
function Set-Page($root, [string] $page, [bool] $open) {
  $toggle = Get-PageToggle $root $page
  if (($toggle.Current.ToggleState -eq 'On') -ne $open) {
    try { $toggle.Toggle() }
    catch {
      $inner = $_.Exception.InnerException
      Write-Host ('DIAG Set-Page {0}: {1} 0x{2:X8} {3}' -f $page, $inner.GetType().FullName, $inner.HResult, $inner.Message)
      try {
        $hwnd = [IntPtr]$root.Current.NativeWindowHandle
        Write-Host "DIAG the root still answers, window $hwnd"
      }
      catch { Write-Host "DIAG the root is gone: $($_.Exception.Message)" }
      $process = Get-Process -Name $Name -ErrorAction SilentlyContinue
      foreach ($p in $process) {
        Write-Host "DIAG process $($p.Id), main window $($p.MainWindowHandle), title '$($p.MainWindowTitle)'"
        $windows = $ae::RootElement.FindAll([System.Windows.Automation.TreeScope]::Children,
          (New-Object System.Windows.Automation.PropertyCondition($ae::ProcessIdProperty, $p.Id)))
        foreach ($w in $windows) {
          Write-Host "DIAG   top-level '$($w.Current.Name)' $($w.Current.ClassName) handle $($w.Current.NativeWindowHandle) $($w.Current.BoundingRectangle)"
          $found = $w.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
            (New-Object System.Windows.Automation.PropertyCondition($ae::AutomationIdProperty, "${page}Toggle")))
          Write-Host "DIAG     has ${page}Toggle: $([bool]$found)"
        }
      }
      $screen = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
      Save-Rect $screen.Left $screen.Top $screen.Right $screen.Bottom "failure-page-$page"
      throw
    }
  }
  Start-Sleep -Milliseconds 600
}

function Set-SettingsScroll($root, [double] $percent) {
  $scroll = (Find-Element $root 'SettingsScroll').GetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern)
  if ($scroll.Current.VerticallyScrollable) { $scroll.SetScrollPercent(-1, $percent) }
  Start-Sleep -Milliseconds 400
}

# What Explorer sends the app's notification icon (id 1, WM_APP + 1, NOTIFYICON_VERSION_4) for a click or a right-click.
# The icon belongs to the app's hidden message window (window class MyApp.MessageWindow), not to the main window.
$trayMessage = 0x8001
$traySelect = [IntPtr]((1 -shl 16) -bor 0x0400)      # NIN_SELECT
$trayContextMenu = [IntPtr]((1 -shl 16) -bor 0x007B) # WM_CONTEXTMENU

# Posts what Explorer would, and lets the app take the foreground as Explorer does on a click.
function Send-TrayMessage([IntPtr] $hwnd, [IntPtr] $trayEvent) {
  [Shot]::AllowSetForegroundWindow([uint32]::MaxValue) | Out-Null
  [Shot]::PostMessage($hwnd, $trayMessage, [IntPtr]::Zero, $trayEvent) | Out-Null
}

# The icon's menu is Windows' own popup menu, a window of the class #32768.
function Find-TrayMenu([int] $processId) {
  for ($i = 0; $i -lt 20; $i++) {
    $handle = [Shot]::FindWindow('#32768', [NullString]::Value)
    if ($handle -ne [IntPtr]::Zero) {
      $menu = $ae::FromHandle($handle)
      if ($menu.Current.ProcessId -eq $processId) { return $menu }
    }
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

# An item of the icon's menu, which is Windows' own, by its text.
function Invoke-MenuItem($menu, [string] $name) {
  $condition = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition($ae::ControlTypeProperty, [System.Windows.Automation.ControlType]::MenuItem)),
    (New-Object System.Windows.Automation.PropertyCondition($ae::NameProperty, $name)))
  $item = $menu.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
  if (-not $item) {
    foreach ($element in $menu.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
      Write-Host "DIAG menu has $($element.Current.ControlType.ProgrammaticName) '$($element.Current.Name)' [$($element.Current.AutomationId)]"
    }
    throw "The notification icon's menu has no item '$name'."
  }
  $item.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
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
  $tray = [Shot]::FindWindow("$Name.MessageWindow", [NullString]::Value) # $null would arrive as ''
  if ($tray -eq [IntPtr]::Zero) { throw 'The app has no message window for its notification icon.' }
  return $tray
}

function Test-Tray($process) {
  $hwnd = $process.MainWindowHandle
  $root = Get-Root $process
  $window = $root.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern)
  $tray = Get-TrayWindow
  $isShown = { [Shot]::IsWindowVisible($hwnd) -and -not [Shot]::IsIconic($hwnd) }

  # Minimizing hides the window in the notification area; the app keeps running.
  $window.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
  Wait-Until { -not [Shot]::IsWindowVisible($hwnd) } 'Minimizing did not hide the window in the notification area.'
  if ($process.HasExited) { throw 'The app exited when minimized.' }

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

  # Starting the app again brings the running copy forward, and the new copy exits.
  $second = Start-Process $Exe -PassThru
  Wait-Until { $second.HasExited } 'A second copy kept running.'
  Wait-Until $isShown 'Starting the app again did not show the running window.'

  # A click on the icon shows the window again.
  $window.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
  Wait-Until { -not [Shot]::IsWindowVisible($hwnd) } 'Minimizing again did not hide the window.'
  Send-TrayMessage $tray $traySelect
  Wait-Until $isShown 'Clicking the notification icon did not show the window.'

  # The icon's menu in both themes: 開啟 shows the window, 結束 exits.
  $window.SetWindowVisualState([System.Windows.Automation.WindowVisualState]::Minimized)
  Wait-Until { -not [Shot]::IsWindowVisible($hwnd) } 'Minimizing a third time did not hide the window.'
  $menu = Save-TrayMenu $process.Id $tray 'dark-5-tray-menu'
  Invoke-MenuItem $menu "開啟 $Name"
  Wait-Until $isShown 'The menu item 開啟 did not show the window.'
  Set-AppTheme $true
  $menu = Save-TrayMenu $process.Id $tray 'light-5-tray-menu'
  Invoke-MenuItem $menu '結束'
  Wait-Until { $process.HasExited } 'The menu item 結束 did not exit the app.'
  Write-Host 'Notification area checks passed.'
}

function Set-WindowState($window, [string] $state) {
  $window.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState($state)
}

# A click of the real mouse pointer, which Windows marks as made by a program.
function Send-Click([double] $x, [double] $y) {
  [Shot]::SetCursorPos([int]$x, [int]$y) | Out-Null
  [Shot]::mouse_event(0x0002, 0, 0, 0, [UIntPtr]::Zero) # MOUSEEVENTF_LEFTDOWN
  [Shot]::mouse_event(0x0004, 0, 0, 0, [UIntPtr]::Zero) # MOUSEEVENTF_LEFTUP
}

# Brings a window forward with a click on its title bar, as Windows lets no background program do it otherwise.
function Select-Window([IntPtr] $hwnd) {
  $rect = New-Object Shot+RECT
  [Shot]::DwmGetWindowAttribute($hwnd, 9, [ref]$rect, 16) | Out-Null # DWMWA_EXTENDED_FRAME_BOUNDS
  Send-Click ($rect.Left + ($rect.Right - $rect.Left) * 0.6) ($rect.Top + 12)
  Wait-Until { [Shot]::GetForegroundWindow() -eq $hwnd } 'A window did not come to the foreground.'
}

# The about page takes the place of the settings page, shows the version the build gave the exe, and fits in the window.
# Leaves the home page open.
function Test-About([IntPtr] $hwnd, $root, [string] $theme) {
  Set-Page $root 'Settings' $true
  Set-Page $root 'About' $true
  if ((Get-PageToggle $root 'Settings').Current.ToggleState -ne 'Off') { throw 'Opening the about page left the settings page open.' }

  $version = (Find-Element $root 'Version').Current.Name
  $stamped = (Get-Item $Exe).VersionInfo.ProductVersion -replace '\+.*$', ''
  if ($version -cne $stamped) { throw "The about page shows version '$version', but the exe has '$stamped'." }
  $bounds = $root.Current.BoundingRectangle
  foreach ($id in 'Version', 'OpenRepository', 'OpenLicense', 'OpenThirdParty') {
    $element = (Find-Element $root $id).Current
    Write-Host "  $id '$($element.Name)' $($element.BoundingRectangle)"
    if (-not $bounds.Contains($element.BoundingRectangle)) { throw "$id does not fit in the window ($bounds)." }
  }

  Save-Window $hwnd "$theme-9-about"
  (Find-Element $root 'Back').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
  Wait-Until { (Get-PageToggle $root 'About').Current.ToggleState -eq 'Off' } 'The back button did not close the about page.'
}

# The about page's links start the browser, which the status line would deny.
function Test-Links($root) {
  Set-Page $root 'About' $true
  foreach ($id in 'OpenRepository', 'OpenLicense', 'OpenThirdParty') {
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
  Test-WindowColor $hwnd $false
  $choices[0].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
  Start-Sleep -Milliseconds 700
  Test-WindowColor $hwnd $true
  Set-Page $root 'Settings' $false
}

function Get-LoginCommand {
  return [Microsoft.Win32.Registry]::GetValue('HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run', $Name, $null)
}

function Switch-StartsAtLogin($root) {
  Set-Page $root 'Settings' $true
  (Find-Element $root 'StartsAtLogin').GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern).Toggle()
  Set-Page $root 'Settings' $false
}

# Turns starting at sign-in on, starts the app with the command Windows would run, and turns it off again there.
# Returns that process, whose window is shown by then.
function Test-LoginStart($process, $root) {
  if (Get-LoginCommand) { throw 'Starting at sign-in is on by default.' }
  Switch-StartsAtLogin $root
  $command = Get-LoginCommand
  if ($command -notmatch '^"(?<exe>.+)" (?<arguments>.+)$') { throw "Unexpected sign-in command '$command'." }
  $program = $Matches.exe; $arguments = $Matches.arguments
  $root.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
  Wait-Until { $process.HasExited } 'Closing the window did not exit the app.'

  $started = Start-Process $program $arguments -PassThru
  $hasWindow = { $started.Refresh(); $started.MainWindowHandle -ne [IntPtr]::Zero }
  Wait-Until { [Shot]::FindWindow("$Name.MessageWindow", [NullString]::Value) -ne [IntPtr]::Zero } 'The app did not start in the background.'
  Start-Sleep -Seconds 3
  if (& $hasWindow) { throw 'Starting at sign-in opened a window.' }
  Get-TrayIconRect (Get-TrayWindow) | Out-Null

  # Another start of that kind leaves it alone; a start by the user shows the window.
  $second = Start-Process $program $arguments -PassThru
  Wait-Until { $second.HasExited } 'A second copy kept running.'
  Start-Sleep -Seconds 1
  if (& $hasWindow) { throw 'A second start at sign-in opened the window.' }
  Start-Process $program
  Wait-Until $hasWindow 'Starting the app did not show the window of the one in the background.'
  Start-Sleep -Seconds 1
  Switch-StartsAtLogin ($ae::FromHandle($started.MainWindowHandle))
  if (Get-LoginCommand) { throw 'Turning off starting at sign-in left its entry.' }
  Write-Host "Starting at sign-in passed: $command"
  return $started
}

# The links start the browser, which comes in front of everything else, so this comes last. Then the window's close button
# exits rather than hiding in the notification area.
function Test-LinksAndClosing {
  $process = Start-App
  $root = Get-Root $process
  Test-Links $root
  $root.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close()
  Wait-Until { $process.HasExited } 'Closing the window did not exit the app.'
  Write-Host 'Closing the window exits.'
  if (Get-AppLog | Select-String '\[(Error|Critical)\]') { throw 'The app logged errors.' }
}

Export-ModuleMember -Function *
