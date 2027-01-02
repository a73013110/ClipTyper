<#
.SYNOPSIS
  Measures what a user notices of an exe before using it: its size, the time from starting it until its window takes input,
  and the memory it then holds. CI writes the figures to the summary of each run, where a change that costs a lot shows.
.PARAMETER Path
  The executables to compare. They take turns, so that whatever else the machine does meets them all.
.PARAMETER Count
  How often each is started. The first start of each is not counted, as it also measures the disk.
.OUTPUTS
  A Markdown table.
#>
param(
  [Parameter(Mandatory)] [string[]] $Path,
  [int] $Count = 20
)

$ErrorActionPreference = 'Stop'

function Get-Median([double[]] $values) {
  $sorted = @($values | Sort-Object)
  $middle = [int][Math]::Floor($sorted.Count / 2)
  if ($sorted.Count % 2) { return $sorted[$middle] }
  return ($sorted[$middle - 1] + $sorted[$middle]) / 2
}

function Measure-Start([string] $exe) {
  $clock = [Diagnostics.Stopwatch]::StartNew()
  $process = [Diagnostics.Process]::Start($exe)
  while ($process.MainWindowHandle -eq [IntPtr]::Zero) {
    if ($process.HasExited) { throw "$exe ended with exit code $($process.ExitCode) before it opened a window." }
    if ($clock.Elapsed.TotalSeconds -gt 60) { throw "$exe did not open its window." }
    Start-Sleep -Milliseconds 5
    $process.Refresh()
  }
  $process.WaitForInputIdle(60000) | Out-Null
  $milliseconds = $clock.Elapsed.TotalMilliseconds

  Start-Sleep -Seconds 1
  $process.Refresh()
  $memory = $process.PrivateMemorySize64
  $process.CloseMainWindow() | Out-Null
  if (-not $process.WaitForExit(10000)) { $process.Kill(); $process.WaitForExit() }
  elseif ($process.ExitCode) { throw "$exe opened a window only to say why it could not start." }
  return @{ Milliseconds = $milliseconds; Memory = $memory }
}

$files = @(Get-Item $Path)
$runs = @{}
foreach ($file in $files) { $runs[$file.FullName] = @() }
for ($i = 0; $i -le $Count; $i++) {
  foreach ($file in $files) {
    $run = Measure-Start $file.FullName
    if ($i) { $runs[$file.FullName] += $run }
  }
}

'| File | Size (MiB) | Start, median (ms) | Start, slowest (ms) | Private memory, median (MiB) |'
'| --- | ---: | ---: | ---: | ---: |'
foreach ($file in $files) {
  $times = [double[]]$runs[$file.FullName].Milliseconds
  $memory = Get-Median ([double[]]$runs[$file.FullName].Memory)
  '| {0} | {1:N1} | {2:N0} | {3:N0} | {4:N0} |' -f $file.Name, ($file.Length / 1MB), (Get-Median $times), ($times | Measure-Object -Maximum).Maximum, ($memory / 1MB)
}
