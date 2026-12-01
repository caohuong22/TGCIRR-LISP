param()
$ErrorActionPreference = 'Stop'

# Dong bo catalog + kiem tra cau hinh dung chung cho ZWCAD (khong con copy .cs).
& (Join-Path $PSScriptRoot 'gen-catalog.ps1')
& (Join-Path $PSScriptRoot 'port-verify.ps1')
Write-Host 'ZWCAD: bien dich truc tiep tu src\ribbon + src\shared (khong can copy file).' -ForegroundColor Green
