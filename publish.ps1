<#
.SYNOPSIS
    發佈 ClipTyper：先跑測試，再在 publish 資料夾產出兩個單一執行檔，也就是 Release 附的檔案：
    ClipTyper.exe                      內含 .NET 執行環境，不需安裝任何東西。
    ClipTyper-framework-dependent.exe  不含執行環境，檔案小很多，但需要先安裝 .NET 10 Desktop Runtime。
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

    # Each publish profile (src\ClipTyper.App\Properties\PublishProfiles) and the name its exe gets in publish\.
    # These are also the file names on a release.
    $builds = [ordered]@{
        'win-x64'                     = 'ClipTyper.exe'
        'win-x64-framework-dependent' = 'ClipTyper-framework-dependent.exe'
    }

    $publishDir = Join-Path $PSScriptRoot 'publish'
    $stagingDir = Join-Path $publishDir 'staging'
    # Start empty, so nothing left over from an earlier publish ends up next to the new files.
    if (Test-Path $publishDir) {
        Remove-Item $publishDir -Recurse -Force
    }

    foreach ($name in $builds.Keys) {
        $output = Join-Path $stagingDir $name
        # -warnaserror: a missing publish profile is only a warning and would silently produce a bare apphost.
        # Strings: PowerShell would split an unquoted -p:Name=Value into two arguments when passing it on.
        $publishArgs = @('src/ClipTyper.App/ClipTyper.App.csproj', "-p:PublishProfile=$name", '-o', $output, '-warnaserror')
        if ($Version) {
            # A global property, so the referenced projects are stamped with the same version.
            $publishArgs += "-p:Version=$Version"
        }
        Invoke-Dotnet publish @publishArgs

        $files = @(Get-ChildItem $output -File)
        if ($files.Count -ne 1) {
            throw "$name 應該只產出一個執行檔，卻產出：$($files.Name -join ', ')"
        }
        $exe = Move-Item $files[0].FullName (Join-Path $publishDir $builds[$name]) -PassThru
        Write-Host ('完成：{0}（版本 {1}，{2:N1} MB）' -f $exe.FullName, $exe.VersionInfo.ProductVersion, ($exe.Length / 1MB)) -ForegroundColor Green
    }
    Remove-Item $stagingDir -Recurse -Force
}
finally {
    Pop-Location
}
