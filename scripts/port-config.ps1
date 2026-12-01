param()
# ===========================================================================
# port-config.ps1 - Kiem tra kien truc dung chung ma nguon 3 host CAD:
#   src\ribbon\ + src\shared\  -> bien dich truc tiep cho AutoCAD / ZWCAD / GstarCAD
#   qua DefineConstants (AUTOCAD / ZWCAD / GSTARCAD) va src\shared\CadCompat.cs.
#   Khong con copy/paste file .cs sang src\zwcad hay src\gscad.
# ===========================================================================

$TgirrrRoot = Split-Path -Parent $PSScriptRoot
$TgirrrRibbonDir = Join-Path $TgirrrRoot 'src\ribbon'
$TgirrrSharedDir = Join-Path $TgirrrRoot 'src\shared'
$TgirrrMenuDir = Join-Path $TgirrrRoot 'src\menu'
$TgirrrMenuFile = 'TGIRR_CAD.mnu'

function Read-TgirrrUtf8([string]$path) {
    return [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::UTF8)
}

function Get-TgirrrPortTargetMeta([string]$TargetName) {
    switch ($TargetName) {
        'ZWCAD' {
            return @{
                Name   = 'ZWCAD'
                Dir    = (Join-Path $TgirrrRoot 'src\zwcad')
                Csproj = (Join-Path $TgirrrRoot 'src\zwcad\TGIRR.Zwcad.csproj')
                Define = 'ZWCAD'
                Bundle = 'TGIRR_CAD_ZWCAD'
            }
        }
        'GstarCAD' {
            return @{
                Name   = 'GstarCAD'
                Dir    = (Join-Path $TgirrrRoot 'src\gscad')
                Csproj = (Join-Path $TgirrrRoot 'src\gscad\TGIRR.Gscad.csproj')
                Define = 'GSTARCAD'
                Bundle = 'TGIRR_CAD_GSTARCAD'
            }
        }
    }
    throw "Target khong ho tro: $TargetName"
}

# Kiem tra khong con file .cs nhan ban, .csproj tro dung nguon chung, va
# moi file dung API CAD deu co nhanh #elif ZWCAD / #elif GSTARCAD.
function Get-TgirrrPortDrift([string]$TargetName) {
    $t = Get-TgirrrPortTargetMeta $TargetName
    $drift = New-Object System.Collections.Generic.List[string]

    if (-not (Test-Path $t.Csproj)) {
        $drift.Add("THIEU CSPROJ: $($t.Csproj)")
        return $drift
    }

    $extraCs = @(Get-ChildItem $t.Dir -Filter *.cs -File -ErrorAction SilentlyContinue)
    foreach ($f in $extraCs) {
        $drift.Add("DU THUA FILE NHAN BAN: $($f.FullName.Substring($TgirrrRoot.Length + 1)) (xoa de dung chung src\ribbon + src\shared)")
    }

    $csprojText = Read-TgirrrUtf8 $t.Csproj
    if ($csprojText -notmatch "\b$($t.Define)\b") {
        $drift.Add("THIEU DefineConstants $($t.Define) trong $($t.Csproj.Substring($TgirrrRoot.Length + 1))")
    }
    if ($csprojText -notmatch '\.\.\\ribbon\\\*\.cs' -or $csprojText -notmatch '\.\.\\shared\\\*\.cs') {
        $drift.Add("CSPROJ chua link ..\ribbon\*.cs va ..\shared\*.cs")
    }

    # Kiem tra moi file dung Autodesk.AutoCAD deu co nhanh ZWCAD/GstarCAD
    $sources = @(Get-ChildItem $TgirrrRibbonDir -Filter *.cs -File | Where-Object { $_.Name -ne 'Plugin.cs' }) +
               @(Get-ChildItem $TgirrrSharedDir -Filter *.cs -File | Where-Object { $_.Name -ne 'CadCompat.cs' })
    foreach ($src in $sources) {
        $text = Read-TgirrrUtf8 $src.FullName
        if ($text -match 'Autodesk\.AutoCAD') {
            if ($text -notmatch '#elif\s+ZWCAD' -or $text -notmatch '#elif\s+GSTARCAD') {
                $drift.Add("THIEU #elif ZWCAD/GSTARCAD trong $($src.FullName.Substring($TgirrrRoot.Length + 1))")
            }
        }
    }

    # Kiem tra DripLayout khong goi truc tiep ctor khong ho tro tren ZWCAD
    foreach ($leaf in @('DripLayoutService.cs', 'DripLayoutCommands.cs')) {
        $p = Join-Path $TgirrrRibbonDir $leaf
        if (Test-Path $p) {
            $txt = Read-TgirrrUtf8 $p
            if ($txt -match 'new\s+Line\s*\(' -or $txt -match 'new\s+Polyline\s*\([^)]' -or $txt -match 'new\s+Plane\s*\(\s*\)') {
                $drift.Add("DUNG CTOR KHONG QUA CadCompat trong src\ribbon\$leaf")
            }
        }
    }

    # Neu da dong goi bundle tren dia thi kiem tra menu khong lech src\menu
    $menuSrc = Join-Path $TgirrrMenuDir $TgirrrMenuFile
    $menuDst = Join-Path $TgirrrRoot "bundle\$($t.Bundle).bundle\Contents\Lisp\$TgirrrMenuFile"
    if ((Test-Path $menuSrc) -and (Test-Path $menuDst)) {
        if ((Read-TgirrrUtf8 $menuDst).Replace("`r`n", "`n") -ne (Read-TgirrrUtf8 $menuSrc).Replace("`r`n", "`n")) {
            $drift.Add("LECH MENU: bundle\$($t.Bundle).bundle\Contents\Lisp\$TgirrrMenuFile")
        }
    }

    return $drift
}
