param([switch]$IncludePreview)
$ErrorActionPreference = 'Stop'
$repo = 'Rolmer666/WinAutoScaler'
$headers = @{ 'User-Agent'='WinAutoScaler-UpdateChecker'; 'Accept'='application/vnd.github+json' }
try {
    $releases = @(Invoke-RestMethod -Uri "https://api.github.com/repos/$repo/releases?per_page=20" -Headers $headers -TimeoutSec 15)
} catch { Write-Warning "No se pudo consultar GitHub: $($_.Exception.Message)"; exit 1 }
$available = @($releases | Where-Object { -not $_.draft -and ($IncludePreview -or -not $_.prerelease) })
if ($available.Count -eq 0) { Write-Host 'No hay versiones publicadas en el canal elegido.'; exit 0 }
$release = $available[0]
$asset = @($release.assets | Where-Object { $_.name -match '^WinAutoScaler-win-x64\.zip$' }) | Select-Object -First 1
if ($null -eq $asset) { Write-Warning "La version $($release.tag_name) no tiene un paquete WinAutoScaler-win-x64.zip."; exit 2 }
Write-Host "Version disponible: $($release.tag_name)"
Write-Host "Publicado: $($release.published_at)"
Write-Host "Tamaño: $([math]::Round($asset.size/1MB,1)) MB"
Write-Host 'Este comprobador NO instala nada automaticamente.'
$choice = Read-Host 'Descargar para revisar e instalar manualmente? (S/N)'
if ($choice -notin @('S','s','SI','Si','si')) { Write-Host 'Cancelado.'; exit 0 }
$destination = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'WinAutoScaler\Downloads'
New-Item -ItemType Directory -Force -Path $destination | Out-Null
$zip = Join-Path $destination ("$($release.tag_name)-$($asset.name)")
try { Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $zip -TimeoutSec 180 -UseBasicParsing } catch { Write-Warning "Descarga fallida: $($_.Exception.Message)"; exit 3 }
$hash = (Get-FileHash -Path $zip -Algorithm SHA256).Hash
Write-Host "Descargado: $zip"
Write-Host "SHA256: $hash"
Write-Warning 'Verifica la procedencia y el hash con el publicado por el proyecto antes de instalar. Este script no valida firmas.'
Start-Process explorer.exe -ArgumentList "/select,`"$zip`""
