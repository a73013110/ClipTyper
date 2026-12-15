<#
.SYNOPSIS
    發佈 ClipTyper：先跑測試，再產出單一執行檔 publish\ClipTyper.exe。
.PARAMETER SkipTests
    跳過測試，例如 CI 已在前面的步驟跑過。
.EXAMPLE
    .\publish.ps1
#>
[CmdletBinding()]
param([switch]$SkipTests)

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
    # Quoted: PowerShell would split an unquoted -p:Name=Value into two arguments when passing it on.
    Invoke-Dotnet publish src/ClipTyper.App/ClipTyper.App.csproj '-p:PublishProfile=win-x64' -warnaserror

    $exe = Get-Item (Join-Path $PSScriptRoot 'publish/ClipTyper.exe')
    Write-Host ('完成：{0}（{1:N1} MB）' -f $exe.FullName, ($exe.Length / 1MB)) -ForegroundColor Green
}
finally {
    Pop-Location
}
