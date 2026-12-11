param([string]$Proyecto=(Get-Location).Path)
$ErrorActionPreference='Stop'
$module=Join-Path $Proyecto 'LocalVelopackUpdate.cs'
$project=Join-Path $Proyecto 'AutoEscalaPro.csproj'
$build=Join-Path $Proyecto 'Build-WinAutoScaler-5.6.ps1'
$tray=Join-Path $Proyecto 'Tray.cs'
foreach($f in @($module,$project,$build,$tray)){if(!(Test-Path $f)){throw "Falta $f"}}
$src=[IO.File]::ReadAllText($project)
$script=[IO.File]::ReadAllText($build)
$gui=[IO.File]::ReadAllText($tray)
if($src -notmatch '<Version>5\.6\.0-preview\.4</Version>'){throw 'Se esperaba version .4 en csproj. No se ha modificado nada.'}
if(!$script.Contains('5.6.0-preview.4')){throw 'Se esperaba preview.4 en script de compilacion.'}
if(!$gui.Contains('VelopackApp.Build().Run()')){throw 'No se encontro el inicio Velopack. No se ha modificado nada.'}
$utf8=New-Object System.Text.UTF8Encoding($false)
foreach($f in @($module,$project,$build,$tray)){Copy-Item $f "$f.bak-preview5" -Force}
# Same-folder copying is intentionally avoided: read contents and write directly.
$replacement=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'LocalVelopackUpdate.cs'))
[IO.File]::WriteAllText($module,$replacement,$utf8)
$src=$src.Replace('<Version>5.6.0-preview.4</Version>','<Version>5.6.0-preview.5</Version>')
$script=$script.Replace('5.6.0-preview.4','5.6.0-preview.5')
# OnFirstRun gives visible confirmation at the first application launch, without starting a second process.
$gui=$gui.Replace('Velopack.VelopackApp.Build().Run();','Velopack.VelopackApp.Build().OnFirstRun(_ => System.Windows.Forms.MessageBox.Show("WinAutoScaler se ha instalado correctamente.", "WinAutoScaler", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information)).Run();')
[IO.File]::WriteAllText($project,$src,$utf8)
[IO.File]::WriteAllText($build,$script,$utf8)
[IO.File]::WriteAllText($tray,$gui,$utf8)
Write-Host 'Preview 5 preparada. Respaldos .bak-preview5 creados.' -ForegroundColor Green
Write-Host 'Compila primero. No instales ni publiques hasta validar en Windows.'
