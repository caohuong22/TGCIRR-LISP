param()
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'port-config.ps1')

# ===========================================================================
# port-verify.ps1 - Kiem tra kien truc dung chung ma nguon 3 host CAD:
#   - src\zwcad va src\gscad chi chua .csproj tro vao src\ribbon + src\shared
#   - CadCompat.cs co du 3 nhanh AUTOCAD / ZWCAD / GSTARCAD
#   - Khong con file .cs nhan ban bi lech
# ===========================================================================

$failures = New-Object System.Collections.Generic.List[string]

Write-Host '== Kiem tra kien truc dung chung 3 host CAD ==' -ForegroundColor Cyan
foreach ($target in @('ZWCAD', 'GstarCAD')) {
    $drift = Get-TgirrrPortDrift $target
    if ($drift.Count -eq 0) {
        Write-Host ("  [OK]   {0} (bien dich truc tiep tu src\ribbon + src\shared)" -f $target) -ForegroundColor Green
    } else {
        foreach ($d in $drift) { $failures.Add("$target : $d"); Write-Host "  [LECH] $target :: $d" -ForegroundColor Red }
    }
}

$compatPath = Join-Path $TgirrrSharedDir 'CadCompat.cs'
if (-not (Test-Path $compatPath)) {
    $failures.Add('Thieu src\shared\CadCompat.cs')
} else {
    $compat = Read-TgirrrUtf8 $compatPath
    if ($compat -notmatch '"AutoCAD"' -or $compat -notmatch '"ZWCAD"' -or $compat -notmatch '"GstarCAD"') {
        $failures.Add('src\shared\CadCompat.cs thieu ten host AutoCAD / ZWCAD / GstarCAD')
    } else {
        Write-Host '  [OK]   src\shared\CadCompat.cs du 3 host' -ForegroundColor Green
    }
}

if ($failures.Count -gt 0) {
    throw ("Port verify failed (" + $failures.Count + "):`n  " + ($failures -join "`n  "))
}
Write-Host '== Port verify OK ==' -ForegroundColor Green
