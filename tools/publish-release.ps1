#requires -Version 7.4
# Only the manual release workflow invokes this script. Never replace a release or force a ref.
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$repo = 'zhonglixun/ClickShowPlusPlus'
$base = $env:GITHUB_SHA
if ($env:GITHUB_ACTIONS -cne 'true' -or $env:GITHUB_EVENT_NAME -cne 'workflow_dispatch' -or
    $env:PUBLISH_RELEASE -cne 'true' -or $env:GITHUB_REPOSITORY -cne $repo -or
    $env:GITHUB_REF -cne 'refs/heads/main' -or !$env:GH_TOKEN -or !$base -or !$env:TESTED_TREE -or
    $base -cnotmatch '^[0-9a-f]{40}$' -or $env:TESTED_TREE -cnotmatch '^[0-9a-f]{40}$' -or
    (git rev-parse HEAD) -cne $base -or
    (git remote get-url --push origin) -cnotin "https://github.com/$repo", "https://github.com/$repo.git") {
    throw 'Expected a confirmed release from the original main branch and tested commit.'
}

. "$PSScriptRoot/release-files.ps1"
$packages = 'release-assets/ci/packages'
$previous = (Get-Content version.txt -Raw).Trim()
$version = $env:RELEASE_VERSION
Set-ReleaseVersion $version
Write-ReleaseFiles $packages
if ((Get-ReleaseTree) -cne $env:TESTED_TREE) { throw 'Generated tree differs from the tested build.' }

$tag = "v$version"
$title = "ClickShow++ $version"
$manifest = Get-Content docs/latest.json -Raw | ConvertFrom-Json
$notes = (Get-Content -LiteralPath "docs/release-notes-$version.md" -Raw).Trim().Replace("`r`n", "`n")
$api = "repos/$repo/releases"

function Assert-Refs([string]$Main, [string]$TaggedCommit) {
    $refs = @(git ls-remote origin refs/heads/main "refs/tags/$tag" "refs/tags/$tag^{}")
    if ($refs -cnotcontains "$Main`trefs/heads/main" -or
        (!$TaggedCommit -and $refs.Count -ne 1) -or
        ($TaggedCommit -and $refs -cnotcontains "$TaggedCommit`trefs/tags/$tag^{}")) {
        throw "Unexpected main or $tag. Inspect the remote; do not force-push."
    }
}

function Assert-Release($Release, [bool]$Draft) {
    if ($Release.id -ne $id -or $Release.draft -ne $Draft -or $Release.prerelease -or
        $Release.tag_name -cne $tag -or $Release.name -cne $title -or $Release.assets.Count -ne 4 -or
        $Release.body.Trim().Replace("`r`n", "`n") -cne $notes -or
        (!$Draft -and $Release.html_url -cne $manifest.page)) { throw "Unexpected release metadata for $tag" }
    foreach ($a in $manifest.assets) {
        $matchesForName = @($Release.assets | Where-Object name -CEQ $a.name)
        $remote = $matchesForName[0]
        if ($matchesForName.Count -ne 1 -or $remote.state -cne 'uploaded' -or $remote.size -ne $a.size -or
            $remote.digest -ine "sha256:$($a.sha256)" -or (!$Draft -and $remote.browser_download_url -cne $a.url)) {
            throw "GitHub verification failed for $($a.name)"
        }
    }
}

Assert-Refs $base ''
if ((gh api "$api/latest" --jq '.tag_name') -cne "v$previous" -or
    (gh api "$api`?per_page=100" --paginate --jq '.[].tag_name') -contains $tag) {
    throw 'Latest release changed or the new version already exists, possibly as a draft.'
}
git config --local user.name 'github-actions[bot]'
git config --local user.email '41898282+github-actions[bot]@users.noreply.github.com'
git commit -m "Release $title"
$commit = git rev-parse HEAD
if ((git rev-parse 'HEAD^{tree}') -cne $env:TESTED_TREE -or (git rev-parse HEAD~1) -cne $base) {
    throw 'Unexpected release commit.'
}
git tag -a $tag -m $title $commit
git push origin "refs/tags/$tag`:refs/tags/$tag"
Assert-Refs $base $commit

$id = [long](gh api $api -X POST -f "tag_name=$tag" -f "target_commitish=$commit" -f "name=$title" `
    -F "body=@docs/release-notes-$version.md" -F draft=true -F prerelease=false --jq '.id')
if ($id -le 0) { throw 'No draft release ID.' }
Write-Host "Created draft $id for $tag ($commit)."
foreach ($a in $manifest.assets) {
    $mime = if ($a.name.EndsWith('.zip')) { 'application/zip' } else { 'application/octet-stream' }
    $null = Invoke-RestMethod -Method Post -Uri "https://uploads.github.com/$api/$id/assets?name=$($a.name)" `
        -Headers @{ Authorization = "Bearer $env:GH_TOKEN" } -MaximumRedirection 0 -TimeoutSec 300 `
        -InFile "$packages/$($a.name)" -ContentType $mime
}
Assert-Release (gh api "$api/$id" | ConvertFrom-Json) $true
Assert-Refs $base $commit
if ((gh api "$api/latest" --jq '.tag_name') -cne "v$previous") { throw 'Latest release changed during upload.' }
gh api "$api/$id" -X PATCH -F draft=false -f make_latest=true --silent

# Retry only the reads: a public release can take a moment to become visible.
for ($i = 0; ; $i++) {
    try {
        Assert-Release (Invoke-RestMethod "https://api.github.com/$api/tags/$tag" -TimeoutSec 30) $false
        Assert-Release (gh api "$api/latest" | ConvertFrom-Json) $false
        break
    } catch {
        if ($i -ge 3) { throw "Check public release $id before updating main. $_" }
        Start-Sleep -Seconds 5
    }
}
Assert-Refs $base $commit
git push origin HEAD:refs/heads/main
Assert-Refs $commit $commit

$expected = (Get-Content docs/latest.json -Raw).Replace("`r`n", "`n")
for ($i = 0; ; $i++) {
    try {
        $client = Invoke-WebRequest "https://raw.githubusercontent.com/$repo/main/docs/latest.json" -TimeoutSec 20
        if ($client.Content.Replace("`r`n", "`n") -ceq $expected) { break }
    } catch { Write-Warning "Could not read the client manifest: $_" }
    if ($i -ge 5) { throw "$tag and main already published. Recheck the client URL after cache expiry; do not republish." }
    Start-Sleep -Seconds 10
}
Write-Host "Published $($manifest.page) and verified the client manifest."
