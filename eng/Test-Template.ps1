<#
.SYNOPSIS
  Makes a new app from this repository as a user of the template would, and puts it through everything its own CI does:
  build, tests, publishing and, with -Desktop, its desktop checks.
.PARAMETER OutDir
  Where the new app goes. Must lie outside this repository, whose build settings would otherwise apply to it too.
.PARAMETER Desktop
  Also runs the new app. See the warning in its tests/Desktop/Test-Desktop.ps1.
#>
param(
  [string] $Name = 'SampleApp',
  [string] $OutDir = (Join-Path ([IO.Path]::GetTempPath()) $Name),
  [switch] $Desktop
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repository = (Get-Item "$PSScriptRoot/..").FullName
if (Test-Path $OutDir) { throw "$OutDir exists already." }

dotnet new install $repository --force
try {
  dotnet new desktopkit --name $Name --output $OutDir --owner sample-owner --description 'Shows what the template makes.'
}
finally {
  dotnet new uninstall $repository
}

Push-Location $OutDir
try {
  $leftovers = Get-ChildItem -Recurse -File -Force | Where-Object { $_.Name -match 'StarterApp|ClipTyper' -or
    (Select-String $_.FullName -Pattern 'StarterApp|ClipTyper|github-owner|一句話說明這個程式' -Quiet) }
  if ($leftovers) { throw "The new app still has names from the template in: $($leftovers.FullName -join ', ')" }

  dotnet build -c Release
  dotnet test -c Release --no-build
  ./publish.ps1 -SkipTests -Version 1.2.3
  if ($Desktop) { ./tests/Desktop/Test-Desktop.ps1 -Exe "publish/$Name.exe" -OutDir screenshots }
}
finally {
  Pop-Location
}
