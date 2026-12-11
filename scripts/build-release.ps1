$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')
$required = @('AutoEscala.csproj','AutoEscalaPro.csproj','Program.cs','Tray.cs')
foreach ($file in $required) { if (-not (Test-Path $file)) { throw "Missing $file. Import the actual project sources first." } }
New-Item -ItemType Directory -Force -Path 'dist' | Out-Null
& dotnet publish '.\AutoEscala.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o '.\dist\motor'
if ($LASTEXITCODE -ne 0) { throw 'Motor build failed' }
& dotnet publish '.\AutoEscalaPro.csproj' -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o '.\dist\gui'
if ($LASTEXITCODE -ne 0) { throw 'GUI build failed' }
$files = @('.\dist\motor\AutoEscala.exe','.\dist\gui\AutoEscalaPro.exe')
foreach ($file in $files) { if (-not (Test-Path $file)) { throw "Missing output $file" } }
New-Item -ItemType Directory -Force -Path '.\dist\package' | Out-Null
Copy-Item $files '.\dist\package' -Force
Get-ChildItem -File -Filter '*.png' | Copy-Item -Destination '.\dist\package' -Force
if (Test-Path '.\AutoEscala.ico') { Copy-Item '.\AutoEscala.ico' '.\dist\package' }
if (Test-Path '.\Instalar.cmd') { Copy-Item '.\Instalar.cmd' '.\dist\package' }
if (Test-Path '.\Desinstalar.cmd') { Copy-Item '.\Desinstalar.cmd' '.\dist\package' }
Get-ChildItem '.\dist\package' -File | Get-FileHash -Algorithm SHA256 | ForEach-Object { "{0}  {1}" -f $_.Hash,(Split-Path $_.Path -Leaf) } | Set-Content '.\dist\package\SHA256SUMS.txt'
Compress-Archive -Path '.\dist\package\*' -DestinationPath '.\dist\WinAutoScaler-win-x64.zip' -Force
Write-Host 'Package ready: dist\WinAutoScaler-win-x64.zip'
