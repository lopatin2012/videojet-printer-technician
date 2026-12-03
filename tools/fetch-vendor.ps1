param(
    [string]$Source = "C:\Program Files (x86)\CLARICOM\CLARiTYConfig\ZBC2.dll"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$vendor = Join-Path $root "vendor"
$lib = Join-Path $root "lib"
$destination = Join-Path $vendor "ZBC2.dll"

New-Item -ItemType Directory -Force $vendor, $lib | Out-Null

if (-not (Test-Path $Source)) {
    throw "Не найден ZBC2.dll: $Source. Укажите путь параметром -Source."
}

Copy-Item $Source $destination -Force
Write-Host "Скопировано: $destination"

$interop = Join-Path $lib "ZBC2.Interop.dll"
if (-not (Test-Path $interop)) {
    $tlbimp = Get-ChildItem "C:\Program Files (x86)\Microsoft SDKs\Windows" -Filter TlbImp.exe -Recurse -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -match 'NETFX 4' } |
        Select-Object -First 1 -ExpandProperty FullName

    if (-not $tlbimp) {
        Write-Warning "TlbImp.exe не найден. Сгенерируйте lib\ZBC2.Interop.dll вручную или возьмите его из репозитория."
    } else {
        & $tlbimp $destination /out:$interop /silent
        Write-Host "Сгенерировано: $interop"
    }
}

Write-Host "Готово. Теперь можно собирать решение."
