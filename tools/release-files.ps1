#requires -Version 7.4
# Run from the repository root in a disposable workspace. No network or credentials.
$releaseBase = 'https://github.com/zhonglixun/ClickShowPlusPlus/releases'
$versionFiles = [ordered]@{
    'version.txt' = 1
    'ClickShow/Properties/AssemblyInfo.cs' = 2
    'ClickShow/app.manifest' = 1
    'ClickShow/app.manifest.normal' = 1
    'ClickShow/app.manifest.elevate' = 1
    'ClickShow/UI/MainWindow.xaml' = 3
    'installer/ClickShow.iss' = 1
}

function Set-ReleaseVersion([string]$Next) {
    $previous = (Get-Content -LiteralPath version.txt -Raw).Trim()
    $published = Get-Content -LiteralPath docs/latest.json -Raw | ConvertFrom-Json
    if ($Next -cnotmatch '\A(0|[1-9][0-9]{0,4})(\.(0|[1-9][0-9]{0,4})){2}\z' -or
        ($Next.Split('.') | Where-Object { [int]$_ -gt 65534 }) -or
        $previous -cne $published.version -or [version]$Next -le [version]$previous) {
        throw "Expected a new X.Y.Z version after $previous, with the previous manifest still in place."
    }
    $notes = Get-Content -LiteralPath "docs/release-notes-$Next.md" -Raw
    if ($notes -cnotmatch ('\A# ClickShow\+\+ ' + [regex]::Escape($Next) + '\r?\n\s*\S') -or
        $notes -match '(?m)^## 下载与校验|/releases/download/') {
        throw "Provide a title and release notes for $Next without the generated download section."
    }
    $pattern = '(?<![0-9])' + [regex]::Escape($previous) + '(?![0-9])'
    foreach ($file in $versionFiles.Keys) {
        $text = Get-Content -LiteralPath $file -Raw
        if ([regex]::Matches($text, $pattern).Count -ne $versionFiles[$file]) {
            throw "Unexpected version references in $file"
        }
        Set-Content -LiteralPath $file -Value ([regex]::Replace($text, $pattern, $Next)) -NoNewline -Encoding utf8NoBOM
    }
}

function Get-ReleaseLink($Asset, [string]$Locale) {
    $large = $Asset.size -ge 1MB
    $n = if ($large) { ($Asset.size / 1MB).ToString('0.0', [cultureinfo]::InvariantCulture) }
         else { [string][math]::Round($Asset.size / 1KB) }
    if ($Locale -in 'de-DE','es-ES','fr-FR','it-IT','pt-BR','ru-RU') { $n = $n.Replace('.', ',') }
    $unit = switch ($Locale) {
        'fr-FR' { if ($large) { 'Mo' } else { 'Ko' } }
        'ru-RU' { if ($large) { 'МБ' } else { 'КБ' } }
        default { if ($large) { 'MB' } else { 'KB' } }
    }
    "[$n $unit]($($Asset.url))"
}

function Write-ReleaseFiles([string]$Packages) {
    $next = (Get-Content -LiteralPath version.txt -Raw).Trim()
    $previous = (Get-Content -LiteralPath docs/latest.json -Raw | ConvertFrom-Json).version
    $names = "ClickShow-Setup-$next.exe", "ClickShow-Setup-$next-lite.exe",
             "ClickShowPlusPlus-Portable-$next.zip", "ClickShowPlusPlus-Portable-$next-lite.zip"
    $files = Get-ChildItem -LiteralPath $Packages -Force
    if (Compare-Object ($names + 'SHA256SUMS.txt') $files.Name -CaseSensitive) {
        throw 'Expected exactly the four Windows packages and SHA256SUMS.txt.'
    }
    $assets = foreach ($name in $names) {
        $file = Get-Item -LiteralPath (Join-Path $Packages $name)
        if ($file.PSIsContainer -or $file.LinkType -or !$file.Length) { throw "Invalid package: $name" }
        [ordered]@{
            name = $name
            url = "$releaseBase/download/v$next/$name"
            sha256 = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
            size = $file.Length
        }
    }
    $checksums = $assets | ForEach-Object { "$($_.sha256)  $($_.name)" }
    if (Compare-Object $checksums (Get-Content -LiteralPath "$Packages/SHA256SUMS.txt") -CaseSensitive) {
        throw 'Package checksums do not match the build.'
    }

    $manifest = [ordered]@{ version = $next; page = "$releaseBase/tag/v$next"; assets = $assets }
    $locales = (Get-ChildItem ClickShow/Languages/*.xaml).BaseName
    $highlights = "docs/whats-new-$next.json"
    if (Test-Path -LiteralPath $highlights) {
        $news = Get-Content -LiteralPath $highlights -Raw | ConvertFrom-Json -AsHashtable
        if ($news -isnot [Collections.IDictionary] -or (Compare-Object $locales @($news.Keys) -CaseSensitive)) {
            throw "Expected all supported languages in $highlights"
        }
        $manifest.whatsNew = $news
    }

    foreach ($locale in $locales) {
        $file = if ($locale -eq 'zh-CN') { 'README.md' } else { "README.$locale.md" }
        $body = Get-Content -LiteralPath $file -Raw
        $heading = "| $previous · Windows x64 |"
        if ([regex]::Matches($body, [regex]::Escape($heading)).Count -ne 1) { throw "Check the table in $file" }
        $body = $body.Replace($heading, "| $next · Windows x64 |")
        foreach ($a in $assets) {
            $oldUrl = $a.url.Replace($next, $previous)
            $pattern = '\[[^\]\r\n]+\]\(' + [regex]::Escape($oldUrl) + '\)'
            if ([regex]::Matches($body, $pattern).Count -ne 1) { throw "Check $oldUrl in $file" }
            $body = [regex]::Replace($body, $pattern, (Get-ReleaseLink $a $locale))
        }
        Set-Content -LiteralPath $file -Value $body -NoNewline -Encoding utf8NoBOM
    }

    $links = $assets | ForEach-Object { Get-ReleaseLink $_ 'zh-CN' }
    $file = "docs/release-notes-$next.md"
    $notes = (Get-Content -LiteralPath $file -Raw).TrimEnd()
    @(
        $notes, '', '## 下载与校验', ''
        '首次使用推荐完整版安装包。Lite 版需要已安装 .NET 8 桌面运行时（x64）。便携版请解压后运行。', ''
        '| Windows x64 | 安装版 | 便携版 |', '| --- | --- | --- |'
        "| 完整版 | $($links[0]) | $($links[2]) |"
        "| Lite | $($links[1]) | $($links[3]) |", ''
        '<details><summary>SHA-256</summary>', '', '```text'
        $checksums
        '```', '', '</details>'
    ) | Set-Content -LiteralPath $file -Encoding utf8NoBOM
    $manifest | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath docs/latest.json -Encoding utf8NoBOM
}

# Compare the complete staged tree across jobs, not just the names of the packages.
function Get-ReleaseTree {
    $next = (Get-Content -LiteralPath version.txt -Raw).Trim()
    git diff --cached --exit-code --quiet
    git add -u -- $versionFiles.Keys 'README*.md' docs/latest.json "docs/release-notes-$next.md"
    git diff --cached --check
    git diff --exit-code --quiet
    git write-tree
}
