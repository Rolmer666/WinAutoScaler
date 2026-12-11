param([string]$Proyecto=(Get-Location).Path)
$ErrorActionPreference='Stop'
$tray=Join-Path $Proyecto 'Tray.cs'
$panel=Join-Path $Proyecto 'UpdatePanel.cs'
$csproj=Join-Path $Proyecto 'AutoEscalaPro.csproj'
foreach($p in @($tray,$panel,$csproj)){if(!(Test-Path $p)){throw "Falta $p"}}
$source=[IO.File]::ReadAllText($tray)
if(!$source.Contains('UpdatePanel.AddTo(generalLayout)')){throw 'No encuentro el panel actual. No se modifica nada.'}
if($source.Contains('WinAutoScaler555Layout')){Write-Host 'El parche ya esta aplicado.';exit 0}
$anchor='UpdatePanel.AddTo(generalLayout);'
$source=$source.Replace($anchor, @'
// WinAutoScaler555Layout: apilar información y actualizaciones, nunca lado a lado.
        generalLayout.FlowDirection=FlowDirection.TopDown;
        generalLayout.WrapContents=false;
        generalLayout.AutoScroll=true;
        generalLayout.Padding=new Padding(18,14,18,12);
        UpdatePanel.AddTo(generalLayout);
'@)
$source=$source.Replace('WinAutoScaler 5.5.3 Preview','WinAutoScaler 5.5.5 Preview').Replace('v5.5.3 ALS','v5.5.5 Preview')
$project=[IO.File]::ReadAllText($csproj)
$project=$project.Replace('<Version>5.5.3</Version>','<Version>5.5.5</Version>').Replace('<FileVersion>5.5.3.0</FileVersion>','<FileVersion>5.5.5.0</FileVersion>')
Copy-Item $tray "$tray.bak-555" -Force
Copy-Item $panel "$panel.bak-555" -Force
Copy-Item $csproj "$csproj.bak-555" -Force
[IO.File]::WriteAllText($tray,$source,[Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText($csproj,$project,[Text.UTF8Encoding]::new($false))
Write-Host 'Parche 5.5.5 aplicado. Copias de seguridad .bak-555 creadas.' -ForegroundColor Green
