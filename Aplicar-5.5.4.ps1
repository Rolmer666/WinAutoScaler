param([string]$Proyecto = (Get-Location).Path)
$ErrorActionPreference='Stop'
$tray=Join-Path $Proyecto 'Tray.cs'
$panel=Join-Path $Proyecto 'UpdatePanel.cs'
if(!(Test-Path $tray) -or !(Test-Path $panel)) { throw 'Ejecuta desde la carpeta del repositorio, con Tray.cs y UpdatePanel.cs.' }
$source=[IO.File]::ReadAllText($tray)
if(!$source.Contains('UpdatePanel.AddTo(generalLayout)')) { throw 'No se encontro la integracion existente. No se modifico nada.' }
$panelSource=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'UpdatePanel.cs'))
Copy-Item $tray "$tray.bak-554" -Force
Copy-Item $panel "$panel.bak-554" -Force
$source=$source.Replace('    bool alsEffectiveDark=false;','')
[IO.File]::WriteAllText($tray,$source,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText($panel,$panelSource,[Text.UTF8Encoding]::new($false))
Write-Host '5.5.4: contraste y controles de Actualizaciones actualizados. Copias .bak-554 creadas.' -ForegroundColor Green
Write-Host 'Compila con el script incluido para copiar el motor junto a la interfaz.'
