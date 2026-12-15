<#
.SYNOPSIS
  Opens ClipTyper, drives it through UI Automation and saves screenshots of its pages in the light and dark themes.
  Used by CI so a change to the interface can be looked at without running it. Switches the current user's app
  theme while it runs, so run it on a build machine, not on your own desktop.
#>
param(
  [Parameter(Mandatory)] [string] $Exe,
  [Parameter(Mandatory)] [string] $SampleText,
  [Parameter(Mandatory)] [string] $OutDir
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class Shot {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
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
  $width = $rect.Right - $rect.Left; $height = $rect.Bottom - $rect.Top
  $bitmap = New-Object System.Drawing.Bitmap $width, $height
  $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
  $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
  $bitmap.Save((Join-Path $OutDir "$name.png"), [System.Drawing.Imaging.ImageFormat]::Png)
  $graphics.Dispose(); $bitmap.Dispose()
  Write-Host "Saved $name ($width x $height)"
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

function Set-SettingsPage($root, [bool] $open) {
  $toggle = (Find-Element $root 'SettingsToggle').GetCurrentPattern([System.Windows.Automation.TogglePattern]::Pattern)
  if (($toggle.Current.ToggleState -eq 'On') -ne $open) { $toggle.Toggle() }
  Start-Sleep -Milliseconds 600
}

function Set-SettingsScroll($root, [double] $percent) {
  $scroll = (Find-Element $root 'SettingsScroll').GetCurrentPattern([System.Windows.Automation.ScrollPattern]::Pattern)
  if ($scroll.Current.VerticallyScrollable) { $scroll.SetScrollPercent(-1, $percent) }
  Start-Sleep -Milliseconds 400
}

Set-AppTheme $true
Set-Clipboard -Value (Get-Content $SampleText -Raw)

$process = Start-Process $Exe -PassThru
$deadline = (Get-Date).AddSeconds(60)
while ($process.MainWindowHandle -eq [IntPtr]::Zero) {
  if ((Get-Date) -gt $deadline -or $process.HasExited) { throw 'ClipTyper did not open its window.' }
  Start-Sleep -Milliseconds 300
  $process.Refresh()
}
Start-Sleep -Seconds 2
$hwnd = $process.MainWindowHandle
$root = $ae::FromHandle($hwnd)

try {
  Save-Window $hwnd 'light-1-empty'
  (Find-Element $root 'LoadClipboardButton').GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
  Start-Sleep -Seconds 1
  Save-Window $hwnd 'light-2-editor'
  Set-SettingsPage $root $true
  Save-Window $hwnd 'light-3-settings'
  Set-SettingsScroll $root 100
  Save-Window $hwnd 'light-4-settings-end'

  # Switch while the app runs, to check that it follows the Windows theme live.
  Set-AppTheme $false
  Save-Window $hwnd 'dark-4-settings-end'
  Set-SettingsScroll $root 0
  Save-Window $hwnd 'dark-3-settings'
  Set-SettingsPage $root $false
  Save-Window $hwnd 'dark-2-editor'
}
finally {
  $process.CloseMainWindow() | Out-Null
  if (-not $process.WaitForExit(10000)) { $process.Kill() }
  Set-AppTheme $true
}
