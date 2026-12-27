# One-time setup per clone: use shared .githooks and register Graphify merge driver.
# Requires: uv tool install graphifyy  (command: graphify)
# Documented in Documentos/Guias/graphify.md

$ErrorActionPreference = "Stop"
Set-Location (Join-Path $PSScriptRoot "..")
$root = (Get-Location).Path

git config --local core.hooksPath .githooks

$graphify = Get-Command graphify -ErrorAction SilentlyContinue
if (-not $graphify) {
    $localBin = Join-Path $env:USERPROFILE ".local\bin\graphify.exe"
    if (Test-Path $localBin) { $graphify = Get-Command $localBin }
}
if (-not $graphify) {
    Write-Error "graphify not found. Run: uv tool install graphifyy"
}

& $graphify.Source hook install | Write-Host
if (Test-Path ".githooks\post-commit") {
    Remove-Item ".githooks\post-commit" -Force
    Write-Host "Removed post-commit (graph rebuild runs in pre-commit instead)."
}

Write-Host "Done. Commits that change code will run graphify update and stage graphify-out/graph.json."