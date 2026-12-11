param([string]$Proyecto=(Get-Location).Path)
$ErrorActionPreference='Stop'
Set-Location $Proyecto
foreach($p in @('AutoEscala.csproj','AutoEscalaPro.csproj','Tray.cs','Program.cs','UpdatePanel.cs')){if(!(Test-Path $p)){throw "Falta $p"}}
& dotnet publish .\AutoEscala.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\dist\motor
if($LASTEXITCODE -ne 0){throw 'Error compilando motor'}
& dotnet publish .\AutoEscalaPro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\dist\gui
if($LASTEXITCODE -ne 0){throw 'Error compilando interfaz'}
Copy-Item .\dist\motor\AutoEscala.exe .\dist\gui\AutoEscala.exe -Force
Write-Host 'Compilado. Motor e interfaz juntos en dist\gui.' -ForegroundColor Green
