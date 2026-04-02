param(
    [Parameter(Mandatory = $true)]
    [string]$Version,

    [string]$Configuration = "Release",

    [switch]$SkipPublish,
    [switch]$SkipUpload
)

$ErrorActionPreference = "Stop"

if (-not $Version.StartsWith("v")) {
    throw "Version must start with 'v' (example: v0.1.1)."
}

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "GDLauncherSync/GDLauncherSync.csproj"
$stagingRoot = Join-Path $env:TEMP "GDLauncherSync-release-$Version"
$publishFdd = Join-Path $stagingRoot "publish-win-x64-fdd"
$publishSc = Join-Path $stagingRoot "publish-win-x64-sc"
$zipFdd = Join-Path $stagingRoot "GDLauncherSync-$Version-win-x64-fdd.zip"
$zipSc = Join-Path $stagingRoot "GDLauncherSync-$Version-win-x64-sc.zip"
$ghPath = "C:\Program Files\GitHub CLI\gh.exe"

Push-Location $repoRoot
try {
    dotnet build "GDLauncherSync.slnx" -nologo -v minimal

    if (-not $SkipPublish) {
        if (Test-Path $stagingRoot) {
            Remove-Item -Recurse -Force $stagingRoot
        }

        New-Item -ItemType Directory -Path $stagingRoot | Out-Null

        dotnet publish $projectPath -c $Configuration -r win-x64 --self-contained false -o $publishFdd
        dotnet publish $projectPath -c $Configuration -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o $publishSc

        Compress-Archive -Path (Join-Path $publishFdd "*") -DestinationPath $zipFdd -Force
        Compress-Archive -Path (Join-Path $publishSc "*") -DestinationPath $zipSc -Force
    }

    if (-not $SkipUpload) {
        if (-not (Test-Path $ghPath)) {
            throw "GitHub CLI not found at '$ghPath'."
        }

        & $ghPath release create $Version --target main --title $Version --generate-notes
        & $ghPath release upload $Version $zipFdd $zipSc --clobber
        & $ghPath release view $Version --json url,assets
    }
}
finally {
    Pop-Location
}

