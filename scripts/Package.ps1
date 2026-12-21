<#
.SYNOPSIS
    Builds the app as one self-contained exe and zips it for a release, at the csproj's version.

.DESCRIPTION
    Runs dotnet publish into artifacts\MyTools-<version>, then puts the exe, its licenses, the user guide
    (docs\user-guide), the shape libraries and the Material icons in artifacts\MyTools-<version>-win-x64.zip, and
    the zip's SHA-256 hash beside it (MyTools-<version>-win-x64.zip.sha256). It changes no file in the repository.

    The release workflow (.github\workflows\release.yml) runs it on the tag that Publish.ps1 pushes. Run it here to try
    a build.

    Files already in the output folder are kept, so a config folder from trying the app there isn't lost.

.EXAMPLE
    .\scripts\Package.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src\CincoVertice.MyTools.Ui.Win\CincoVertice.MyTools.Ui.Win.csproj'

$found = [regex]::Match([System.IO.File]::ReadAllText($project), '<Version>(\d+\.\d+\.\d+)</Version>')

if (-not $found.Success) {
    throw "No <Version>major.minor.patch</Version> in $project"
}

$version = $found.Groups[1].Value
$outputFolder = Join-Path $repoRoot "artifacts\MyTools-$version"

& dotnet publish $project `
    --configuration Release `
    --runtime win-x64 `
    --self-contained true `
    --output $outputFolder `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host "Published $version to $outputFolder" -ForegroundColor Green

# The user guide goes next to the exe as docs\user-guide, the path new scripts' comments give, where the help window
# reads it. The publish copies it there too, but adds to what's there: copied fresh here, so a page removed from the
# guide isn't left over from an earlier publish
$guideFolder = Join-Path $outputFolder 'docs\user-guide'

if (Test-Path $guideFolder) {
    Remove-Item $guideFolder -Recurse -Force
}

New-Item -ItemType Directory -Path $guideFolder -Force | Out-Null
Copy-Item (Join-Path $repoRoot 'docs\user-guide\*') $guideFolder -Recurse

# The diagram editor's shape libraries go next to the exe as library, a folder per library, which its images panel
# reads. Copied fresh too, so a shape removed from a library isn't left over from an earlier publish
$libraryFolder = Join-Path $outputFolder 'library'

if (Test-Path $libraryFolder) {
    Remove-Item $libraryFolder -Recurse -Force
}

New-Item -ItemType Directory -Path $libraryFolder -Force | Out-Null
Copy-Item (Join-Path $repoRoot 'src\CincoVertice.MyTools.Ui.Win\Diagramming\Library\*') $libraryFolder -Recurse

# The file explorer's Material icons go next to the exe as materialicons: the JSON naming them and their SVG files.
# Copied fresh too, so an icon a newer theme removed isn't left over
$iconsFolder = Join-Path $outputFolder 'materialicons'

if (Test-Path $iconsFolder) {
    Remove-Item $iconsFolder -Recurse -Force
}

New-Item -ItemType Directory -Path (Join-Path $iconsFolder 'icons') -Force | Out-Null
$iconsSource = Join-Path $repoRoot 'src\CincoVertice.MyTools.Ui.Win\FileExplorer\MaterialIcons'
Copy-Item (Join-Path $iconsSource 'material-icons.json') $iconsFolder
Copy-Item (Join-Path $iconsSource 'icons\*.svg') (Join-Path $iconsFolder 'icons')

# The exe, the licenses, which Roboto's requires to go along with the font inside it, the guide, the shape
# libraries and the Material icons. Not the whole folder: it can also have a config folder from trying the app there
$zip = Join-Path $repoRoot "artifacts\MyTools-$version-win-x64.zip"
$zipped = @(
    (Join-Path $outputFolder '*.exe'),
    (Join-Path $outputFolder 'licenses'),
    (Join-Path $outputFolder 'docs'),
    $libraryFolder,
    $iconsFolder
)

Compress-Archive -Path $zipped -DestinationPath $zip -Force

Write-Host "Zipped to $zip" -ForegroundColor Green

# The hash, for the release notes: saved beside the zip as sha256sum writes it, which the release workflow attaches
# and quotes in the draft release
$hash = (Get-FileHash $zip -Algorithm SHA256).Hash.ToLowerInvariant()
$hashFile = "$zip.sha256"
[System.IO.File]::WriteAllText($hashFile, "$hash *$(Split-Path -Leaf $zip)`n", [System.Text.UTF8Encoding]::new($false))
Write-Host "SHA-256: $hash" -ForegroundColor Green
Write-Host "Saved in $hashFile"
