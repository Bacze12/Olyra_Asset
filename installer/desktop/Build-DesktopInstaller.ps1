param(
    [string]$Version = "1.0.0",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$projectPath = Join-Path $repoRoot "ITInventorySystem\ITInventorySystem.csproj"
$publishDir = Join-Path $repoRoot "artifacts\desktop\publish"
$installerDir = Join-Path $repoRoot "artifacts\desktop\installer"
$issPath = Join-Path $PSScriptRoot "ITInventorySystem.Desktop.iss"
$isccCandidates = @(
    "C:\Program Files (x86)\Inno Setup 6\ISCC.exe",
    "C:\Program Files\Inno Setup 6\ISCC.exe",
    (Join-Path $env:LOCALAPPDATA "Programs\Inno Setup 6\ISCC.exe")
)

if (Test-Path $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}

if (-not (Test-Path $installerDir)) {
    New-Item -ItemType Directory -Path $installerDir | Out-Null
}

dotnet publish $projectPath `
    -c $Configuration `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $publishDir

$isccPath = $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $isccPath) {
    throw "No se encontro ISCC.exe. Instala Inno Setup 6 para generar el instalador."
}

& $isccPath "/DMyAppVersion=$Version" $issPath

Write-Host ""
Write-Host "Publish listo en: $publishDir"
Write-Host "Instalador generado en: $installerDir"
