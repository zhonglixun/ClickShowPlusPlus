#requires -Version 7.4
# Offline checks using the real version files and tiny, non-executable package fixtures.
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/release-files.ps1"

function Assert-Rejected([scriptblock]$Run, [string]$Reason) {
    try { & $Run } catch {
        if ($_.Exception.Message -notmatch $Reason) { throw }
        return
    }
    throw "Expected failure: $Reason"
}

$root = (Resolve-Path "$PSScriptRoot/..").Path
$temp = Join-Path $root "release-assets/check-$([guid]::NewGuid())"
$dir = New-Item -ItemType Directory -Path $temp
Push-Location $dir
try {
    $null = New-Item -ItemType Directory -Path docs, ClickShow/Languages, ClickShow/Properties, ClickShow/UI, installer, packages
    foreach ($file in $versionFiles.Keys + @('docs/latest.json', 'README*.md', 'ClickShow/Languages/*.xaml')) {
        Copy-Item "$root/$file" -Destination (Split-Path "./$file")
    }
    $old = Get-Content docs/latest.json -Raw | ConvertFrom-Json
    $next = '65534.65534.65534'
    foreach ($v in $old.version, '0.0.0', 'v9.0.0', '09.0.0', '65535.0.0', "9.0.0`n") {
        Assert-Rejected { Set-ReleaseVersion $v } 'Expected a new'
    }
    $notes = "docs/release-notes-$next.md"
    Assert-Rejected { Set-ReleaseVersion $next } 'release-notes-'
    Set-Content $notes "# ClickShow++ $next`n`nOffline test"
    Set-ReleaseVersion $next

    $sums = foreach ($asset in $old.assets) {
        $name = $asset.name.Replace($old.version, $next)
        Set-Content "packages/$name" $name
        "$((Get-FileHash "packages/$name").Hash)  $name"
    }
    Set-Content packages/SHA256SUMS.txt $sums
    Rename-Item -LiteralPath "packages/$name" -NewName wrong.zip
    Assert-Rejected { Write-ReleaseFiles packages } 'Expected exactly'
    Rename-Item -LiteralPath packages/wrong.zip -NewName $name
    Set-Content packages/extra.txt 'extra'
    Assert-Rejected { Write-ReleaseFiles packages } 'Expected exactly'
    Remove-Item -LiteralPath packages/extra.txt
    Add-Content "packages/$name" 'changed'
    Assert-Rejected { Write-ReleaseFiles packages } 'checksums'
    Set-Content "packages/$name" $name
    Set-Content "docs/whats-new-$next.json" '{"zh-CN":{}}'
    Assert-Rejected { Write-ReleaseFiles packages } 'all supported languages'
    Remove-Item -LiteralPath "docs/whats-new-$next.json"

    Write-ReleaseFiles packages
    $result = Get-Content docs/latest.json -Raw | ConvertFrom-Json -AsHashtable
    if ($result.version -cne $next -or $result.Contains('whatsNew') -or $result.assets.Count -ne 4) {
        throw 'Incorrect maintenance manifest.'
    }
    foreach ($readme in Get-ChildItem README*.md) {
        $body = Get-Content -LiteralPath $readme -Raw
        foreach ($a in $result.assets) {
            if (!$body.Contains($a.url)) { throw "Missing $($a.name) in $readme" }
        }
    }
    if (Compare-Object $sums (Get-Content $notes | Where-Object { $_ -match '^[0-9A-F]{64}  ' })) {
        throw 'Missing download checksums.'
    }
    Write-Host 'Release file checks passed.'
} finally {
    Pop-Location
    if ((Resolve-Path -LiteralPath $temp).Path -ceq $dir.FullName -and $dir.Parent.FullName -eq (Join-Path $root 'release-assets')) {
        Remove-Item -LiteralPath $dir.FullName -Recurse -Force
    }
}
