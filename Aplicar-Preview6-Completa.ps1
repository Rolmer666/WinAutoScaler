param([string]$Proyecto=(Get-Location).Path)
$ErrorActionPreference='Stop'
$tray=Join-Path $Proyecto 'Tray.cs'
$module=Join-Path $Proyecto 'LocalVelopackUpdate.cs'
$project=Join-Path $Proyecto 'AutoEscalaPro.csproj'
$build=Join-Path $Proyecto 'Build-WinAutoScaler-5.6.ps1'
foreach($p in @($tray,$module,$project,$build)){if(!(Test-Path $p)){throw "Falta $p"}}
$t=[IO.File]::ReadAllText($tray)
$x=[IO.File]::ReadAllText($project)
$b=[IO.File]::ReadAllText($build)
$m=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'LocalVelopackUpdate.cs'))
if($t.Contains('ShowAfterVelopackRestart') -and $x.Contains('5.6.0-preview.6')){Write-Host 'Preview 6 ya aplicada.';exit 0}
if(!$x.Contains('<Version>5.6.0-preview.5</Version>')){throw 'Se esperaba proyecto Preview 5. No se modifica nada.'}
if(!$b.Contains('5.6.0-preview.5')){throw 'Se esperaba build Preview 5. No se modifica nada.'}
if(!$t.Contains('    readonly NotifyIcon icon;') -or !$t.Contains('        debounce.Start();')){throw 'Tray.cs tiene estructura diferente. No se modifica nada.'}
$old='Velopack.VelopackApp.Build().OnFirstRun(_ => System.Windows.Forms.MessageBox.Show("WinAutoScaler se ha instalado correctamente.", "WinAutoScaler", System.Windows.Forms.MessageBoxButtons.OK, System.Windows.Forms.MessageBoxIcon.Information)).Run();'
if(!$t.Contains($old)){throw 'No encuentro el hook Velopack esperado. No se modifica nada.'}
# Validate all prerequisites before touching any file.
$utf8=New-Object System.Text.UTF8Encoding($false)
$t=$t.Replace('    readonly NotifyIcon icon;', '    internal static bool ShowAfterVelopackRestart = false;' + "`r`n" + '    readonly NotifyIcon icon;')
$t=$t.Replace($old,'Velopack.VelopackApp.Build().OnRestarted(_ => ShowAfterVelopackRestart = true).Run();')
$insert=@'
        // On a Velopack restart, show the existing settings window on the UI thread.
        if (ShowAfterVelopackRestart) {
            ShowAfterVelopackRestart = false;
            var showTimer = new System.Windows.Forms.Timer { Interval = 650 };
            showTimer.Tick += (_, _) => {
                showTimer.Stop(); showTimer.Dispose();
                try {
                    OpenSettings();
                    if (settings != null && !settings.IsDisposed) {
                        if (settings.WindowState == FormWindowState.Minimized) settings.WindowState = FormWindowState.Normal;
                        settings.Show(); settings.Activate(); settings.BringToFront();
                    }
                } catch (Exception ex) {
                    File.AppendAllText(Log, DateTime.Now + " Velopack UI restart: " + ex.Message + Environment.NewLine);
                }
            };
            showTimer.Start();
        }
'@
$t=$t.Replace('        debounce.Start();','        debounce.Start();' + "`r`n" + $insert)
$x=$x.Replace('5.6.0-preview.5','5.6.0-preview.6')
$b=$b.Replace('5.6.0-preview.5','5.6.0-preview.6')
foreach($p in @($tray,$module,$project,$build)){Copy-Item $p "$p.bak-preview6-completa" -Force}
[IO.File]::WriteAllText($tray,$t,$utf8)
[IO.File]::WriteAllText($module,$m,$utf8)
[IO.File]::WriteAllText($project,$x,$utf8)
[IO.File]::WriteAllText($build,$b,$utf8)
Write-Host 'Preview 6 completa aplicada: dialogo adaptable, reinicio visible y version alineada.' -ForegroundColor Green
Write-Host 'Compila y prueba antes de instalar o publicar.'
