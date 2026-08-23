param(
    [Parameter(Mandatory = $true)]
    [ValidateScript({ Test-Path -LiteralPath $_ -PathType Leaf })]
    [string] $ApkPath,
    [string] $ReleaseNotes = "Kratke napomene o izdanju."
)

$ErrorActionPreference = 'Stop'
$projectPath = Join-Path $PSScriptRoot '..\src\FurnitureCuttingAssistant\FurnitureCuttingAssistant.csproj'
[xml] $project = Get-Content -LiteralPath $projectPath
$version = [string] $project.Project.PropertyGroup.ApplicationDisplayVersion
$versionCode = [int] $project.Project.PropertyGroup.ApplicationVersion
$apk = Get-Item -LiteralPath $ApkPath
if ($apk.Extension -ne '.apk' -or $apk.Length -lt 4) { throw 'The supplied file is not a non-empty APK.' }
$hash = (Get-FileHash -LiteralPath $apk.FullName -Algorithm SHA256).Hash.ToLowerInvariant()
$assetName = 'rs.izracunajme.app-Signed.apk'

$apksigner = Get-Command apksigner -ErrorAction SilentlyContinue
if ($null -ne $apksigner) {
    & $apksigner.Source verify --verbose --print-certs $apk.FullName
    if ($LASTEXITCODE -ne 0) { throw 'APK signature verification failed.' }
} else { Write-Warning 'apksigner is not on PATH; verify the signature before publishing.' }

[ordered]@{
    version = $version
    versionCode = $versionCode
    apkUrl = "https://github.com/aleksdev00/dcformacalc/releases/download/v$version/$assetName"
    releaseNotes = $ReleaseNotes
    minimumVersionCode = 1
    publishedAt = (Get-Date).ToUniversalTime().ToString('o')
    sha256 = $hash
} | ConvertTo-Json
