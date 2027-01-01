<#
.SYNOPSIS
  Opens StarterApp, drives it as a user would and saves screenshots of its pages in the light and dark themes. Checks what
  only a real desktop can show: what DesktopTesting.psm1 checks for every app, and below it what this app adds.
  CI runs it. It switches the current user's app theme and what starts at sign-in, so run it on a build machine, not on your
  own desktop.
#>
param(
  [Parameter(Mandatory)] [string] $Exe,
  [Parameter(Mandatory)] [string] $OutDir
)

$ErrorActionPreference = 'Stop'
Import-Module "$PSScriptRoot/../../eng/DesktopTesting.psm1" -Force

Start-DesktopTest -Exe $Exe -OutDir $OutDir
Set-AppTheme $true
$process = Start-App
$hwnd = $process.MainWindowHandle
$root = Get-Root $process

try {
  Save-Window $hwnd 'light-1-home'
  Set-Page $root 'Settings' $true
  Save-Window $hwnd 'light-3-settings'
  Test-About $hwnd $root 'light'
  Test-ThemeChoice $hwnd $root

  # A name entered in the settings is on the home page at once.
  Set-Page $root 'Settings' $true
  (Find-Element $root 'UserName').GetCurrentPattern([System.Windows.Automation.ValuePattern]::Pattern).SetValue('小明')
  (Find-Element $root 'StartsAtLogin').SetFocus() # Leaving the field takes the name over.
  Set-Page $root 'Settings' $false
  $greeting = (Find-Element $root 'Greeting').Current.Name
  if ($greeting -ne '你好，小明') { throw "The home page greets with '$greeting'." }

  # Switch while the app runs, to check that it follows the Windows theme live.
  Set-AppTheme $false
  Save-Window $hwnd 'dark-1-home'
  Set-Page $root 'Settings' $true
  Save-Window $hwnd 'dark-3-settings'
  Test-About $hwnd $root 'dark'

  $process = Test-LoginStart $process $root
  Test-Tray $process
  Test-LinksAndClosing
  Test-RenamedExe
}
finally {
  Stop-DesktopTest $process
}
