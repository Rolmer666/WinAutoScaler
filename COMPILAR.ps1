param([string]$Destination = 'Portable')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {throw 'Necesitas .NET SDK 10'}
$version = ([xml](Get-Content WinAutoScaler/WinAutoScaler.csproj -Raw)).Project.PropertyGroup.Version
dotnet publish .\AutoEscala\AutoEscala.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true "-p:Version=$version" -o .\_build\motor
if ($LASTEXITCODE -ne 0) {throw 'Error compilando motor'}
dotnet publish .\WinAutoScaler\WinAutoScaler.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o .\_build\interfaz
if ($LASTEXITCODE -ne 0) {throw 'Error compilando interfaz'}
New-Item -ItemType Directory -Force (Join-Path $Destination Data) | Out-Null
Copy-Item assets/AutoEscala.ico -Destination $Destination -Force
Copy-Item .\_build\motor\AutoEscala.exe, .\_build\interfaz\AutoEscalaPro.exe -Destination $Destination -Force
foreach ($icon in 'Logo','Monitor','Portatil') {
    foreach ($suffix in '','-Light','-Dark') {
        Copy-Item "assets/$icon$suffix.png" -Destination $Destination -Force
    }
}
Write-Host "WinAutoScaler $version en $Destination"
