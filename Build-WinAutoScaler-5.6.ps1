param(
    [string]$ProjectRoot = (Get-Location).Path,
    [string]$Version = '5.6.0-preview.6',
    [switch]$SkipVelopack
)
$ErrorActionPreference = 'Stop'
Set-Location $ProjectRoot
foreach ($name in @('AutoEscala.csproj','AutoEscalaPro.csproj','Tray.cs','Program.cs','LocalVelopackUpdate.cs','UpdatePanel.cs')) {
    if (-not (Test-Path $name)) { throw "Falta $name en $ProjectRoot" }
}
$projectXml = [xml](Get-Content '.\AutoEscalaPro.csproj' -Raw)
$projectVersion = [string]$projectXml.Project.PropertyGroup.Version
if ($projectVersion -ne $Version) { throw "Versiones distintas: proyecto=$projectVersion, paquete=$Version. Corrige antes de generar la release." }
$dist = Join-Path $ProjectRoot 'dist\v56'
$motor = Join-Path $dist 'motor'
$gui = Join-Path $dist 'gui'
$portable = Join-Path $dist 'portable'
$release = Join-Path $dist 'velopack'
New-Item -ItemType Directory -Force -Path $motor,$gui,$release | Out-Null
if (Test-Path $portable) { Remove-Item $portable -Recurse -Force }
New-Item -ItemType Directory -Force -Path $portable | Out-Null
Write-Host 'Compilando motor...' -ForegroundColor Cyan
& dotnet publish '.\AutoEscala.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $motor
if ($LASTEXITCODE -ne 0) { throw 'Fallo al compilar motor' }
Write-Host 'Compilando interfaz...' -ForegroundColor Cyan
& dotnet publish '.\AutoEscalaPro.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o $gui
if ($LASTEXITCODE -ne 0) { throw 'Fallo al compilar interfaz' }
foreach ($file in @('AutoEscala.exe','AutoEscalaPro.exe')) {
    $from = if ($file -eq 'AutoEscala.exe') { Join-Path $motor $file } else { Join-Path $gui $file }
    if (-not (Test-Path $from)) { throw "Falta salida $from" }
    Copy-Item $from $portable -Force
}
Get-ChildItem -File -Filter '*.png' | Copy-Item -Destination $portable -Force
if (Test-Path 'AutoEscala.ico') { Copy-Item 'AutoEscala.ico' $portable -Force }
$readme = Join-Path $ProjectRoot 'LEEME-PORTABLE.txt'
if (Test-Path $readme) { Copy-Item $readme $portable -Force }
$portableZip = Join-Path $dist 'WinAutoScaler-5.6-Portable-win-x64.zip'
Compress-Archive -Path (Join-Path $portable '*') -DestinationPath $portableZip -Force
Write-Host "Portable: $portableZip" -ForegroundColor Green
if ($SkipVelopack) { Write-Host 'Velopack omitido por solicitud.'; exit 0 }
if (-not (Get-Command vpk -ErrorAction SilentlyContinue)) { throw 'No se encuentra vpk. Instala la herramienta Velopack antes de generar Setup.exe.' }
$arguments = @('pack','--packId','Rolmer666.WinAutoScaler','--packVersion',$Version,'--packDir',$portable,'--mainExe','AutoEscalaPro.exe','--packTitle','WinAutoScaler','--outputDir',$release,'--channel','win-preview','--runtime','win-x64')
if (Test-Path 'AutoEscala.ico') { $arguments += @('--icon',(Join-Path $ProjectRoot 'AutoEscala.ico')) }
Write-Host 'Empaquetando instalador Velopack...' -ForegroundColor Cyan
& vpk @arguments
if ($LASTEXITCODE -ne 0) { throw 'Velopack no pudo empaquetar. El ZIP portable sigue disponible.' }
$setup = Join-Path $release 'Rolmer666.WinAutoScaler-win-preview-Setup.exe'
$full = Get-ChildItem $release -Filter "*${Version}*full.nupkg" -File
if (-not (Test-Path $setup) -or -not $full) { throw 'Faltan Setup.exe o paquete full.nupkg.' }
Write-Host "Paquetes Velopack: $release" -ForegroundColor Green
Write-Warning 'Candidato sin firma digital: valida instalacion, reinicio visible, perfiles y actualizacion antes de publicar.'
