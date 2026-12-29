#requires -Version 7.4
# Only a release build updates files in its disposable workspace.
param(
    [string]$OutputDirectory = "release-assets/windows-$(Get-Date -Format yyyyMMdd-HHmmss-fff)",
    [string]$ReleaseVersion
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true

function Assert-Product([System.IO.FileInfo]$File) {
    $info = $File.VersionInfo
    if ($info.ProductName.Trim() -cne 'ClickShow++' -or
        $info.CompanyName.Trim() -cne 'zhonglixun' -or
        $info.ProductVersion.Trim() -cne $version -or
        "$($info.FileMajorPart).$($info.FileMinorPart).$($info.FileBuildPart)" -cne $version) {
        throw "Unexpected product, maintainer or version: $File"
    }
}

function Test-Build {
    dotnet test ClickShow.Tests/ClickShow.Tests.csproj -c Release --nologo `
        --environment "CLICKSHOW_DATA_DIR=$build/test-profile" --environment CLICKSHOW_TEST_DESKTOP=0 `
        --results-directory $build --logger 'trx;LogFileName=tests.trx'
    $tests = [xml](Get-Content -LiteralPath "$build/tests.trx" -Raw)
    if ([int]$tests.TestRun.ResultSummary.Counters.passed -lt 1) { throw 'No tests passed' }
}

Push-Location "$PSScriptRoot/.."
try {
    $release = $PSBoundParameters.ContainsKey('ReleaseVersion')
    if ($release) {
        if ($env:GITHUB_ACTIONS -ne 'true' -and (Test-Path -LiteralPath .git)) {
            throw 'Use a disposable source copy without .git for a local release rehearsal.'
        }
        . "$PSScriptRoot/release-files.ps1"
        Set-ReleaseVersion $ReleaseVersion
    }
    $version = (Get-Content -LiteralPath version.txt -Raw).Trim()
    if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Invalid version.txt' }
    $iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
    if (!(Test-Path -LiteralPath $iscc -PathType Leaf)) { $iscc = (Get-Command ISCC.exe).Source }

    # Never mix an earlier build, local settings or a previously signed file into the packages.
    $build = (New-Item -ItemType Directory -Path $OutputDirectory).FullName
    $packages = (New-Item -ItemType Directory -Path "$build/packages").FullName
    New-Item -ItemType Directory -Path "$build/installer" | Out-Null
    Copy-Item -LiteralPath installer/ClickShow.iss, installer/ChineseSimplified.isl -Destination "$build/installer"
    if (!$release) { Test-Build }

    foreach ($flavor in 'full', 'lite') {
        $full = $flavor -eq 'full'
        $suffix = if ($full) { '' } else { '-lite' }
        $publish = if ($full) { "$build/publish" } else { "$build/publish-fd" }
        dotnet publish ClickShow/ClickShow.csproj -c Release -r win-x64 --nologo -o $publish `
            --self-contained $full.ToString().ToLowerInvariant() -p:PublishSingleFile=true `
            -p:IncludeNativeLibrariesForSelfExtract=true "-p:EnableCompressionInSingleFile=$full" `
            -p:DebugType=None -p:DebugSymbols=false

        $expected = @('ClickShow.exe', 'THIRD-PARTY-NOTICES.txt')
        if ($full) { $expected += 'DOTNET-THIRD-PARTY-NOTICES.txt' }
        $payload = Get-ChildItem -LiteralPath $publish -Force
        if ((Compare-Object $expected $payload.Name -CaseSensitive) -or
            ($payload | Where-Object { $_.PSIsContainer -or !$_.Length }) -or
            (Get-FileHash "$publish/THIRD-PARTY-NOTICES.txt").Hash -ne
            (Get-FileHash ClickShow/THIRD-PARTY-NOTICES.txt).Hash) {
            throw "Unexpected $flavor payload in $publish"
        }
        $exe = Get-Item -LiteralPath "$publish/ClickShow.exe"
        Assert-Product $exe
        if (($full -and $exe.Length -lt 40MB) -or (!$full -and $exe.Length -gt 10MB)) {
            throw "Unexpected $flavor executable size"
        }

        $zip = "$packages/ClickShowPlusPlus-Portable-$version$suffix.zip"
        [IO.Compression.ZipFile]::CreateFromDirectory($publish, $zip)
        & $iscc /Q "/DBuildFlavor=$flavor" "/O$packages" "$build/installer/ClickShow.iss"
        Assert-Product (Get-Item -LiteralPath "$packages/ClickShow-Setup-$version$suffix.exe")
    }

    $files = Get-ChildItem -LiteralPath $packages -File | Sort-Object Name
    if ($files.Count -ne 4) { throw 'Expected two installers and two portable packages' }
    $files | ForEach-Object { "$((Get-FileHash -LiteralPath $_.FullName).Hash)  $($_.Name)" } |
        Set-Content -LiteralPath "$packages/SHA256SUMS.txt" -Encoding ascii
    if ($release) {
        # The repository tests require the real installer hashes, not placeholders.
        Write-ReleaseFiles $packages
        Test-Build
    }
    Write-Host "Unsigned Windows x64 builds: $packages"
} finally {
    Pop-Location
}
