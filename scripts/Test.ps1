<#
.SYNOPSIS
    Builds the solution and runs its tests, as GitHub Actions does before a release.

.DESCRIPTION
    Builds src\CincoVertice.MyTools.sln in Release into artifacts\test (not the projects' bin folders, which Visual
    Studio may hold while it runs the app), then runs each test project's exe, xunit's own runner. Stops with an error
    when any test fails, after running them all.

    The tests come in two suites. Core is everything that needs no Windows: common's Utils and Application tests and
    MyTools.Ui.Tests, which gate a release. Windows is Common.WinApi.Tests and MyTools.Ui.Win.Tests: windows, Windows'
    APIs. Tests that need a desktop someone isn't using (the real mouse or keyboard, the foreground, the screen, media)
    carry [Trait("Category", "Desktop")]; -NoDesktop leaves them out, as CI does.

.PARAMETER Suite
    Core, Windows, or All (the default).

.PARAMETER NoDesktop
    Leaves out the tests that need a desktop of their own.

.PARAMETER NoBuild
    Runs the tests built last, without building again.

.EXAMPLE
    .\scripts\Test.ps1

.EXAMPLE
    .\scripts\Test.ps1 -Suite Windows -NoDesktop
#>
[CmdletBinding()]
param(
    [ValidateSet('Core', 'Windows', 'All')]
    [string] $Suite = 'All',

    [switch] $NoDesktop,

    [switch] $NoBuild
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$artifacts = Join-Path $repoRoot 'artifacts\test'

$core = @(
    'CincoVertice.Common.Utils.Tests',
    'CincoVertice.Common.Application.Tests',
    'CincoVertice.Common.Application.Calculator.Tests',
    'CincoVertice.Common.Application.Scripting.Tests',
    'CincoVertice.MyTools.Ui.Tests'
)
$windows = @(
    'CincoVertice.Common.WinApi.Tests',
    'CincoVertice.MyTools.Ui.Win.Tests'
)

$projects = switch ($Suite) {
    'Core' { $core }
    'Windows' { $windows }
    'All' { $core + $windows }
}

if (-not $NoBuild) {
    & dotnet build (Join-Path $repoRoot 'src\CincoVertice.MyTools.sln') --configuration Release --artifacts-path $artifacts

    if ($LASTEXITCODE -ne 0) {
        throw "dotnet build failed with exit code $LASTEXITCODE"
    }
}

$runnerArguments = @()

if ($NoDesktop) {
    $runnerArguments += '-trait-', 'Category=Desktop'
}

$failed = @()

foreach ($project in $projects) {
    $exe = Join-Path $artifacts "bin\$project\release\$project.exe"

    if (-not (Test-Path $exe)) {
        throw "$exe isn't there: build first, or leave out -NoBuild"
    }

    Write-Host ''
    Write-Host $project -ForegroundColor Cyan
    & $exe @runnerArguments

    if ($LASTEXITCODE -ne 0) {
        $failed += $project
    }
}

Write-Host ''

if ($failed.Count -gt 0) {
    throw "Tests failed in: $($failed -join ', ')"
}

Write-Host "All tests passed ($Suite$(if ($NoDesktop) { ', no desktop' }))." -ForegroundColor Green
