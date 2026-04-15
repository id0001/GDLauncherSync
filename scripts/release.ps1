param(
    [string]$Configuration = "Release",

    [switch]$SkipPublish,
    [switch]$SkipUpload
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "GDLauncherSync/GDLauncherSync.csproj"
$ghPath = "C:\Program Files\GitHub CLI\gh.exe"

function Get-ProjectVersion {
    param(
        [Parameter(Mandatory = $true)]
        [string]$ProjectPath
    )

    [xml]$project = Get-Content -Path $ProjectPath
    $version = $project.Project.PropertyGroup |
        Where-Object { $_.Version } |
        Select-Object -ExpandProperty Version -First 1

    if ([string]::IsNullOrWhiteSpace($version)) {
        throw "No <Version> value found in '$ProjectPath'."
    }

    return $version.Trim()
}

$projectVersion = Get-ProjectVersion -ProjectPath $projectPath
$releaseTag = "v$projectVersion"

Write-Host "Release  : $releaseTag"
Write-Host "Config   : $Configuration"
Write-Host "Publish  : $(-not $SkipPublish)"
Write-Host "Upload   : $(-not $SkipUpload)"
Write-Host ""

$stagingRoot = Join-Path $env:TEMP "GDLauncherSync-release-$releaseTag"
$publishFdd = Join-Path $stagingRoot "publish-win-x64-fdd"
$publishSc = Join-Path $stagingRoot "publish-win-x64-sc"
$zipFdd = Join-Path $stagingRoot "GDLauncherSync-$releaseTag-win-x64-fdd.zip"
$zipSc = Join-Path $stagingRoot "GDLauncherSync-$releaseTag-win-x64-sc.zip"

Push-Location $repoRoot
try {
    dotnet build "GDLauncherSync.slnx" -c $Configuration -nologo -v minimal

    if (-not $SkipPublish) {
        if (Test-Path $stagingRoot) {
            Remove-Item -Recurse -Force $stagingRoot
        }

        New-Item -ItemType Directory -Path $stagingRoot | Out-Null

        dotnet publish $projectPath -c $Configuration -r win-x64 --self-contained false -p:DebugSymbols=false -o $publishFdd
        dotnet publish $projectPath -c $Configuration -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugSymbols=false -o $publishSc

        Compress-Archive -Path (Join-Path $publishFdd "*") -DestinationPath $zipFdd -Force
        Compress-Archive -Path (Join-Path $publishSc "*") -DestinationPath $zipSc -Force
    }

    if (-not $SkipUpload) {
        if (-not (Test-Path $ghPath)) {
            throw "GitHub CLI not found at '$ghPath'."
        }

        & $ghPath release create $releaseTag --target main --title $releaseTag --generate-notes
        & $ghPath release upload $releaseTag $zipFdd $zipSc --clobber
        & $ghPath release view $releaseTag --json url,assets
    }
}
finally {
    Pop-Location
}

