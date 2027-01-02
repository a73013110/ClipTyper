<#
.SYNOPSIS
  Opens ClipTyper, drives it as a user would and saves screenshots of its pages in the light and dark themes. Checks what
  only a real desktop can show: typing into Notepad, stopping and resuming it, with the progress overlay never taking the
  focus, and what DesktopTesting.psm1 checks for every app.
  CI runs it. It switches the current user's app theme and what starts at sign-in, so run it on a build machine, not on your
  own desktop.
#>
param(
  [Parameter(Mandatory)] [string] $Exe,
  [Parameter(Mandatory)] [string] $OutDir
)

$ErrorActionPreference = 'Stop'
Import-Module "$PSScriptRoot/../../eng/DesktopTesting.psm1" -Force
$ae = [System.Windows.Automation.AutomationElement]

# What Windows sends ClipTyper's message window when a global hotkey is pressed. Hotkey 1 types the clipboard; 2 resumes,
# and exists only while there is something to resume.
function Send-Hotkey([int] $id) {
  [Shot]::PostMessage((Get-TrayWindow), 0x0312, [IntPtr]$id, [IntPtr]::Zero) | Out-Null
}

# The overlay's window, found by its title, or an element in it; nothing while it is not shown.
function Find-Overlay([int] $processId, [string] $automationId) {
  $condition = New-Object System.Windows.Automation.AndCondition(
    (New-Object System.Windows.Automation.PropertyCondition($ae::ProcessIdProperty, $processId)),
    (New-Object System.Windows.Automation.PropertyCondition($ae::NameProperty, 'ClipTyper 輸入進度')))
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
  foreach ($id in 'OverlayHeadline', 'OverlayHint', 'OverlayProgress', 'OverlayFigures', 'OverlayResume', 'OverlayDismiss') {
    $element = Find-Overlay $processId $id
    if ($element) {
      Write-Host "  $id '$($element.Current.Name)' $($element.Current.BoundingRectangle)"
      if (-not $bounds.Contains($element.Current.BoundingRectangle)) { throw "$id does not fit in the overlay ($bounds)." }
    }
  }

  # The progress bar spans the card: a window smaller than its card would cut off the right and the bottom.
  $bar = Find-Overlay $processId 'OverlayProgress'
  if (-not $bar) { return }
  $left = $bar.Current.BoundingRectangle.Left - $bounds.Left
  $right = $bounds.Right - $bar.Current.BoundingRectangle.Right
  if ([Math]::Abs($left - $right) -gt 1) { throw "The overlay has $left pixels on the left of its progress bar, but $right on the right." }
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

# Waits until typing has stopped; returns how many characters the overlay says were typed. It must also tell the user to
# check the last one.
function Wait-Stopped([int] $processId) {
  Wait-Until { Find-Overlay $processId 'OverlayResume' } 'The overlay does not offer to resume.'
  $figures = (Find-Overlay $processId 'OverlayFigures').Current.Name
  if ($figures -notmatch '([\d,]+)/[\d,]+') { throw "The overlay does not say how far typing got: '$figures'." }
  $typed = [int]($Matches[1] -replace ',', '')
  $hint = (Find-Overlay $processId 'OverlayHint').Current.Name
  if ($hint -notmatch '請確認最後一個字') { throw "The overlay does not say to check the last character: '$hint'." }
  return $typed
}

# The empty editor says what to do, and stops once it has text.
function Test-EmptyEditor($root, [bool] $isEmpty) {
  $guide = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
    (New-Object System.Windows.Automation.PropertyCondition($ae::NameProperty, '在這裡貼上或輸入文字')))
  $isShown = $guide -and -not $guide.Current.IsOffscreen
  if ($isShown -ne $isEmpty) { throw "The editor's guidance is $(if ($isShown) { 'shown over text' } else { 'missing while it is empty' })." }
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

Start-DesktopTest -Exe $Exe -OutDir $OutDir
Set-AppTheme $true
Set-Clipboard -Value (Get-Content "$PSScriptRoot/../ClipTyper.InputLab/sample.sql" -Raw)

$process = Start-App
$hwnd = $process.MainWindowHandle
$root = Get-Root $process

try {
  Save-Window $hwnd 'light-1-empty'
  Test-EmptyEditor $root $true
  (Find-Element $root 'LoadClipboardButton').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
  Start-Sleep -Seconds 1
  Save-Window $hwnd 'light-2-editor'
  Test-EmptyEditor $root $false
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
  Test-Tray $process
  Test-LinksAndClosing
  Test-RenamedExe
}
finally {
  Stop-DesktopTest $process
}
