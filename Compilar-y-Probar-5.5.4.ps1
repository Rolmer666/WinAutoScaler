param([string]$Proyecto=(Get-Location).Path)
$ErrorActionPreference='Stop'
Set-Location $Proyecto
foreach($file in @('AutoEscala.csproj','AutoEscalaPro.csproj','Program.cs','Tray.cs','UpdatePanel.cs')) { if(!(Test-Path $file)){throw "Falta $file"} }
& dotnet publish .\AutoEscala.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\dist\motor
if($LASTEXITCODE -ne 0){throw 'Fallo al compilar el motor'}
& dotnet publish .\AutoEscalaPro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\dist\gui
if($LASTEXITCODE -ne 0){throw 'Fallo al compilar la interfaz'}
Copy-Item .\dist\motor\AutoEscala.exe .\dist\gui\AutoEscala.exe -Force
Write-Host 'Compilacion completada. Motor copiado junto a GUI.' -ForegroundColor Green
Write-Host 'Cierra la instancia anterior y prueba .\dist\gui\AutoEscalaPro.exe'
