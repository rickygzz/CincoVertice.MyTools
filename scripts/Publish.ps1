<#
.SYNOPSIS
    Releases the next version: runs the tests, then commits the version, tags it and pushes, so GitHub Actions makes
    the release.

.DESCRIPTION
    In this order, stopping at the first problem:

    1. Checks it can release: on the dev branch, no tracked file changed but the csproj's version (untracked files
       don't count), common with no changes, and no tag v<version> yet, here or on GitHub.
    2. Sets <Version> in the Ui.Win csproj (unless -Bump None), keeping its BOM and line endings.
    3. Runs the tests (scripts\Test.ps1 -NoDesktop). If any fails, the csproj goes back to the old version and nothing
       is committed.
    4. Commits the csproj as "Version <version>." (only that file, when it changed), tags that commit v<version>,
       pushes common when it has commits GitHub hasn't, then pushes dev and the tag.

    The tag starts the release workflow (.github\workflows\release.yml), which runs the tests again, builds the zip
    with Package.ps1 and makes a draft release with it. Publishing the draft, with its notes, is done on GitHub.

.PARAMETER Bump
    Which part of the version to increase: Major (1.2.3 to 2.0.0), Minor (1.3.0), Patch (1.2.4, the default), or None
    to release the version the csproj has, as after /release, which sets it.

.PARAMETER WithDesktopTests
    Also runs the tests that need the desktop to themselves (the real mouse and keyboard): don't touch them meanwhile.

.EXAMPLE
    .\scripts\Publish.ps1 -Bump None

.EXAMPLE
    .\scripts\Publish.ps1 -Bump Minor
#>
[CmdletBinding()]
param(
    [ValidateSet('Major', 'Minor', 'Patch', 'None')]
    [string] $Bump = 'Patch',

    [switch] $WithDesktopTests
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$commonFolder = Join-Path $repoRoot 'common'
$projectPath = 'src/CincoVertice.MyTools.Ui.Win/CincoVertice.MyTools.Ui.Win.csproj'
$project = Join-Path $repoRoot $projectPath

function Invoke-Git([string] $folder) {
    & git -C $folder @args

    if ($LASTEXITCODE -ne 0) {
        throw "git $($args -join ' ') failed with exit code $LASTEXITCODE"
    }
}

function Write-Step([string] $text) {
    Write-Host ''
    Write-Host $text -ForegroundColor Cyan
}

function Write-Project([string] $text, [bool] $hasBom) {
    [System.IO.File]::WriteAllText($project, $text, [System.Text.UTF8Encoding]::new($hasBom))
}

# The version, read and worked out before anything changes

$bytes = [System.IO.File]::ReadAllBytes($project)
$hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
$original = [System.IO.File]::ReadAllText($project)

$versionPattern = '<Version>(\d+)\.(\d+)\.(\d+)</Version>'
$found = [regex]::Match($original, $versionPattern)

if (-not $found.Success) {
    throw "No <Version>major.minor.patch</Version> in $project"
}

$major = [int]$found.Groups[1].Value
$minor = [int]$found.Groups[2].Value
$patch = [int]$found.Groups[3].Value
$oldVersion = "$major.$minor.$patch"

$version = switch ($Bump) {
    'Major' { "$($major + 1).0.0" }
    'Minor' { "$major.$($minor + 1).0" }
    'Patch' { "$major.$minor.$($patch + 1)" }
    'None' { $oldVersion }
}

$tag = "v$version"

# 1. Whether it can be released: the tag gets what's committed, so the tests must run on just that

Write-Step "Checking that $tag can be released"

$branch = (& git -C $repoRoot branch --show-current).Trim()

if ($branch -ne 'dev') {
    throw "This is branch '$branch': releases come from dev."
}

# Tracked files only: notes and scratch files nobody committed don't go in the tag, and don't stop it
$changed = @(& git -C $repoRoot status --porcelain --untracked-files=no | Where-Object { -not $_.EndsWith($projectPath) })

if ($changed.Count -gt 0) {
    Write-Host 'Changed and not committed, so not in the tag, though the tests would run on them:'
    $changed | ForEach-Object { Write-Host "    $_" }
    throw 'Commit or stash them first.'
}

if (@(& git -C $commonFolder status --porcelain --untracked-files=no).Count -gt 0) {
    throw 'common has changes not committed: commit them there, then the submodule here.'
}

if (& git -C $repoRoot tag --list $tag) {
    throw "Tag $tag is there already, on $((& git -C $repoRoot log -1 --format='%h %s' $tag).Trim())."
}

Invoke-Git $repoRoot fetch --quiet --tags origin

if (& git -C $repoRoot ls-remote --tags origin "refs/tags/$tag") {
    throw "Tag $tag is on GitHub already."
}

# 2. The version

if ($version -ne $oldVersion) {
    Write-Step "Version: $oldVersion -> $version"
    Write-Project ([regex]::new($versionPattern).Replace($original, "<Version>$version</Version>", 1)) $hasBom
}
else {
    Write-Step "Version: $version"
}

# 3. The tests, on what the tag will have

Write-Step 'Running the tests'
$passed = $false

try {
    $testArguments = @{}

    if (-not $WithDesktopTests) {
        $testArguments.NoDesktop = $true
    }

    & (Join-Path $PSScriptRoot 'Test.ps1') @testArguments
    $passed = $true
}
finally {
    if (-not $passed) {
        Write-Project $original $hasBom
        Write-Host ''
        Write-Host "The tests didn't pass: nothing was committed, and the version is $oldVersion again." -ForegroundColor Red
    }
}

# 4. Commit, tag and push, in the order the tag needs: the commit that sets the version, and the common commit it
# refers to on GitHub, or the workflow can't check it out

if (& git -C $repoRoot status --porcelain '--' $projectPath) {
    Write-Step "Committing the csproj as 'Version $version.'"
    # Only that file, even when others are staged
    Invoke-Git $repoRoot commit -m "Version $version." '--' $projectPath
}

Write-Step "Tagging $tag on $((& git -C $repoRoot log -1 --format='%h %s').Trim())"
Invoke-Git $repoRoot tag $tag

# Windows PowerShell turns a native command's error output into an error, which would stop the script here
$ErrorActionPreference = 'Continue'
$commonUpstream = & git -C $commonFolder rev-parse --abbrev-ref '@{upstream}' 2>$null
$commonFailed = $LASTEXITCODE -ne 0
$ErrorActionPreference = 'Stop'

if ($commonFailed) {
    Write-Warning "common's branch follows none on GitHub, so it isn't pushed: push it yourself if it has commits."
}
elseif ([int](& git -C $commonFolder rev-list --count '@{upstream}..HEAD') -gt 0) {
    Write-Step "Pushing common to $commonUpstream"
    # To the branch it follows, by name, whatever its own is called: origin/dev is origin, HEAD:dev
    $remote, $remoteBranch = $commonUpstream.Trim() -split '/', 2
    Invoke-Git $commonFolder push $remote "HEAD:$remoteBranch"
}

Write-Step "Pushing $branch and $tag to origin"
Invoke-Git $repoRoot push origin $branch
Invoke-Git $repoRoot push origin $tag

# Where the workflow runs and the draft appears, from the csproj's repository, as the app's update check reads it
$repository = [regex]::Match($original, '<RepositoryUrl>([^<]+)</RepositoryUrl>').Groups[1].Value.TrimEnd('/')

Write-Host ''
Write-Host "Pushed $tag. GitHub Actions now tests it again, builds the zip and makes a draft release." -ForegroundColor Green

if ($repository) {
    Write-Host "Follow it at $repository/actions; the draft will be at $repository/releases." -ForegroundColor Green
    Start-Process "$repository/actions"
}
