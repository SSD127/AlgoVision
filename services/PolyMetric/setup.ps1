# PolyMetric icin Python ortamini kurar (bir kez calistirilir, internet gerekir).
$ErrorActionPreference = 'Stop'
$venv = Join-Path $PSScriptRoot '.venv'
$python = Join-Path $venv 'Scripts\python.exe'
if (-not (Test-Path $python)) { python -m venv $venv }
& $python -m pip install --disable-pip-version-check --only-binary=:all: -r (Join-Path $PSScriptRoot 'backend\requirements.txt')
if ($LASTEXITCODE -ne 0) { throw 'Paketler kurulamadi.' }
Write-Host 'PolyMetric hazir. AlgoVision acildiginda servis kendiliginden baslar.'
