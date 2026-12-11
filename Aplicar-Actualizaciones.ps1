param([string]$Proyecto = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
$tray = Join-Path $Proyecto 'Tray.cs'
$project = Join-Path $Proyecto 'AutoEscalaPro.csproj'
if (!(Test-Path $tray) -or !(Test-Path $project)) { throw 'Ejecuta desde la raiz de fuentes WinAutoScaler (Tray.cs y AutoEscalaPro.csproj).' }
$source = [IO.File]::ReadAllText($tray)
if ($source.Contains('UpdatePanel.AddTo(generalLayout)')) { Write-Host 'Actualizaciones ya integradas.'; exit 0 }
$anchor = 'generalLayout.Controls.Add(generalInfo);generalTab.Controls.Add(generalLayout);'
if (!$source.Contains($anchor)) { throw 'No se encuentra el punto de integracion en Tray.cs. No se ha cambiado nada.' }
$xml = [IO.File]::ReadAllText($project)
if (!$xml.Contains('<Compile Include="Tray.cs"')) { throw 'No se encuentra la lista explicita de fuentes en el proyecto. No se ha cambiado nada.' }
Copy-Item $tray "$tray.before-updates.bak" -Force
Copy-Item $project "$project.before-updates.bak" -Force
$source = $source.Replace($anchor, $anchor + [Environment]::NewLine + '        UpdatePanel.AddTo(generalLayout);')
$xml = $xml.Replace('<Compile Include="Tray.cs"', '<Compile Include="UpdatePanel.cs" /><Compile Include="Tray.cs"')
[IO.File]::WriteAllText($tray,$source,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText($project,$xml,[Text.UTF8Encoding]::new($false))
Write-Host 'Integrado en General. Ejecuta Compilar.cmd o dotnet publish para comprobar.' -ForegroundColor Green
