<#
.SYNOPSIS
    發佈 ClipTyper：先跑測試，再產出單一執行檔 publish\ClipTyper.exe。
.PARAMETER SkipTests
    跳過測試，例如 CI 已在前面的步驟跑過。
.PARAMETER Version
    寫進執行檔的版本，例如 1.2.3 或 1.2.3-beta.1。發版流程從 git tag 帶入；省略時沿用 Directory.Build.props 的開發版本。
.EXAMPLE
    .\publish.ps1
.EXAMPLE
    .\publish.ps1 -Version 1.2.3
#>
[CmdletBinding()]
param(
    [switch]$SkipTests,
    [string]$Version
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Invoke-Dotnet {
    & dotnet @args
    if ($LASTEXITCODE -ne 0) {
        throw "dotnet $($args[0]) 失敗（結束碼 $LASTEXITCODE）。"
    }
}

Push-Location $PSScriptRoot
try {
    if (-not $SkipTests) {
        Invoke-Dotnet test --solution ClipTyper.slnx -c Release
    }

    # -warnaserror: a missing publish profile is only a warning and would silently produce a bare apphost.
    # Strings: PowerShell would split an unquoted -p:Name=Value into two arguments when passing it on.
    $publishArgs = @('src/ClipTyper.App/ClipTyper.App.csproj', '-p:PublishProfile=win-x64', '-warnaserror')
    if ($Version) {
        # A global property, so the referenced projects are stamped with the same version.
        $publishArgs += "-p:Version=$Version"
    }
    Invoke-Dotnet publish @publishArgs

    $exe = Get-Item (Join-Path $PSScriptRoot 'publish/ClipTyper.exe')
    Write-Host ('完成：{0}（版本 {1}，{2:N1} MB）' -f $exe.FullName, $exe.VersionInfo.ProductVersion, ($exe.Length / 1MB)) -ForegroundColor Green
}
finally {
    Pop-Location
}
