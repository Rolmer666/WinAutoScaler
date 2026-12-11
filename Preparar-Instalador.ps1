param([string]$ProjectRoot = (Get-Location).Path)
$ErrorActionPreference='Stop'
Set-Location $ProjectRoot
foreach($f in @('AutoEscala.csproj','AutoEscalaPro.csproj','Program.cs','Tray.cs')) { if(!(Test-Path $f)) { throw "Falta $f. Ejecuta desde la raiz de WinAutoScaler." } }
$dist=Join-Path $ProjectRoot 'dist\install'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
& dotnet publish '.\AutoEscala.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o '.\dist\motor'
if($LASTEXITCODE -ne 0){throw 'Error compilando motor'}
& dotnet publish '.\AutoEscalaPro.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o '.\dist\gui'
if($LASTEXITCODE -ne 0){throw 'Error compilando GUI'}
Copy-Item '.\dist\motor\AutoEscala.exe','.\dist\gui\AutoEscalaPro.exe' $dist -Force
Get-ChildItem -File -Filter '*.png' | Copy-Item -Destination $dist -Force
if(Test-Path 'AutoEscala.ico'){Copy-Item 'AutoEscala.ico' $dist -Force}
Copy-Item (Join-Path $PSScriptRoot 'Instalar-WinAutoScaler.cmd') $dist
Copy-Item (Join-Path $PSScriptRoot 'Desinstalar-WinAutoScaler.cmd') $dist
Copy-Item (Join-Path $PSScriptRoot 'Comprobar-Actualizaciones.ps1') $dist
$zip=Join-Path $ProjectRoot 'dist\WinAutoScaler-Installer-Preview.zip'
Compress-Archive -Path (Join-Path $dist '*') -DestinationPath $zip -Force
Write-Host "Paquete preparado: $zip"
Write-Warning 'Este es un instalador por script, NO Velopack ni autoactualizacion silenciosa.'
