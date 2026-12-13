# MYG Electrical ekran görüntülerini demo veriyle (samples/*.myge) docs/screenshots klasörüne alır.
# Geliştirici aracı: tools klasörü CI'da derlenmez, kurulum paketine ve release'e girmez.
# Gerçek ayarlara/kütüphane klasörüne dokunmaz: %TEMP% altında boş kütüphane ve ayar dosyası kurulur.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'docs\screenshots'
$bin = Join-Path $env:TEMP 'myg-screenshots\Electrical-bin'

dotnet build (Join-Path $PSScriptRoot 'Screenshots\Screenshots.csproj') -c Release -o $bin --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Derleme başarısız' }
& (Join-Path $bin 'MYG.Electrical.Screenshots.exe') $out
if ($LASTEXITCODE -ne 0) { throw 'Ekran görüntüsü alınamadı' }
Remove-Item (Join-Path $env:TEMP 'myg-screenshots\Electrical-demo-veri') -Recurse -Force -ErrorAction SilentlyContinue
Write-Host "Ekran görüntüleri: $out"
