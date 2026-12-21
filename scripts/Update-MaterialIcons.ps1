<#
.SYNOPSIS
    Brings the file explorer's Material icons to a release of Material Icon Theme (VS Code's).

.DESCRIPTION
    Downloads the release's package (material-icon-theme-<version>.vsix) from
    github.com/material-extensions/vscode-material-icon-theme and puts its icons, the JSON that names them
    (dist\material-icons.json) and its MIT license in src\CincoVertice.MyTools.Ui.Win\FileExplorer\MaterialIcons,
    replacing what's there, so an icon the release removed goes too. VERSION.txt there says which release it is.

    It changes files in the repository and commits nothing: build, run the tests (FileIconThemeShippedTests draws
    every icon) and look over the change before committing it.

.PARAMETER Version
    The release, as its tag without the v: 5.41.0.

.EXAMPLE
    .\scripts\Update-MaterialIcons.ps1 -Version 5.41.0
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$target = Join-Path $repoRoot 'src\CincoVertice.MyTools.Ui.Win\FileExplorer\MaterialIcons'
$url = 'https://github.com/material-extensions/vscode-material-icon-theme/releases/download/' +
    "v$Version/material-icon-theme-$Version.vsix"

# Downloaded and unzipped in a folder of its own, outside the repository
$work = Join-Path ([System.IO.Path]::GetTempPath()) "material-icons-$([guid]::NewGuid().ToString('N'))"
New-Item -ItemType Directory -Path $work | Out-Null

try {
    $package = Join-Path $work 'theme.zip'
    Write-Host "Downloading $url"
    Invoke-WebRequest -Uri $url -OutFile $package -UseBasicParsing

    $unzipped = Join-Path $work 'package'
    Expand-Archive -Path $package -DestinationPath $unzipped
    $extension = Join-Path $unzipped 'extension'
    $manifest = Join-Path $extension 'dist\material-icons.json'
    $icons = Join-Path $extension 'icons'

    if (-not (Test-Path $manifest) -or -not (Test-Path $icons)) {
        throw "The package has no dist\material-icons.json or icons folder: its layout changed"
    }

    if (Test-Path $target) {
        Remove-Item $target -Recurse -Force
    }

    New-Item -ItemType Directory -Path (Join-Path $target 'icons') -Force | Out-Null
    Copy-Item (Join-Path $icons '*.svg') (Join-Path $target 'icons')
    Copy-Item $manifest $target
    Copy-Item (Join-Path $extension 'LICENSE.txt') (Join-Path $target 'LICENSE.txt')
    [System.IO.File]::WriteAllText(
        (Join-Path $target 'VERSION.txt'),
        "Material Icon Theme $Version, from $url`n",
        [System.Text.UTF8Encoding]::new($false))

    $count = (Get-ChildItem (Join-Path $target 'icons') -Filter '*.svg').Count
    Write-Host "Material Icon Theme $Version`: $count icons in $target" -ForegroundColor Green
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
