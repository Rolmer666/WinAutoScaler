param([string]$Proyecto=(Get-Location).Path)
$ErrorActionPreference='Stop'
$panel=Join-Path $Proyecto 'UpdatePanel.cs'
$project=Join-Path $Proyecto 'AutoEscalaPro.csproj'
if(!(Test-Path $panel) -or !(Test-Path $project)){throw 'Faltan UpdatePanel.cs o AutoEscalaPro.csproj'}
$src=[IO.File]::ReadAllText($panel)
$xml=[IO.File]::ReadAllText($project)
if($src.Contains('LocalVelopackUpdate.CheckAndApplyAsync')){Write-Host 'Ya integrado.';exit 0}
$anchor='        parent.Controls.Add(card);'
if(!$src.Contains($anchor)){throw 'Estructura de UpdatePanel.cs desconocida. No se cambia nada.'}
if(!$xml.Contains('<Compile Include="UpdatePanel.cs"')){throw 'UpdatePanel.cs no aparece en csproj. No se cambia nada.'}
if(!$xml.Contains('PackageReference Include="Velopack"')){throw 'Primero instala NuGet Velopack 1.2.161.'}
Copy-Item $panel "$panel.bak-local-update" -Force
Copy-Item $project "$project.bak-local-update" -Force
$replacement=@'
        parent.Controls.Add(card);
        var localTest = new Button { Text = "Probar actualización local Velopack", AutoSize = true, Margin = new Padding(0, 8, 0, 8) };
        parent.Controls.Add(localTest);
        localTest.Click += async (_, _) => {
            localTest.Enabled = false;
            try { await LocalVelopackUpdate.CheckAndApplyAsync(parent.FindForm() ?? parent); }
            finally { if (!localTest.IsDisposed) localTest.Enabled = true; }
        };
'@
$src=$src.Replace($anchor,$replacement)
$xml=$xml.Replace('<Compile Include="UpdatePanel.cs"','<Compile Include="LocalVelopackUpdate.cs" /><Compile Include="UpdatePanel.cs"')
[IO.File]::WriteAllText($panel,$src,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText($project,$xml,[Text.UTF8Encoding]::new($false))
Write-Host 'UpdateManager local integrado. Compila, empaqueta una NUEVA preview y pruebala en instalación Velopack.' -ForegroundColor Green
