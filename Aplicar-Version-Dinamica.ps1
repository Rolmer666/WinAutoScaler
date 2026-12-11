param([string]$Proyecto=(Get-Location).Path,[string]$Version='5.6.0-preview.4')
$ErrorActionPreference='Stop'
$tray=Join-Path $Proyecto 'Tray.cs'
$proj=Join-Path $Proyecto 'AutoEscalaPro.csproj'
$build=Join-Path $Proyecto 'Build-WinAutoScaler-5.6.ps1'
foreach($p in @($tray,$proj,$build)){if(!(Test-Path $p)){throw "Falta $p"}}
$utf8=New-Object System.Text.UTF8Encoding($false)
$source=[IO.File]::ReadAllText($tray)
if($source.Contains('WinAutoScalerVersion.Display')){Write-Host 'La version dinamica ya esta integrada.';exit 0}
$matches=[regex]::Matches($source,'(?:WinAutoScaler|AutoEscala Pro) 5\.5\.5 Preview|v5\.5\.5 Preview')
if($matches.Count -lt 2){throw "No encuentro suficientes etiquetas fijas de 5.5.5 (encontradas: $($matches.Count)). No se modifica nada."}
$xml=[IO.File]::ReadAllText($proj)
if($xml -notmatch '<Version>[^<]+</Version>'){throw 'No encuentro Version en csproj.'}
$buildText=[IO.File]::ReadAllText($build)
if(!$buildText.Contains("5.6.0-preview.3")){throw 'No encuentro preview.3 en el script de empaquetado.'}
Copy-Item $tray "$tray.bak-version" -Force
Copy-Item $proj "$proj.bak-version" -Force
Copy-Item $build "$build.bak-version" -Force
$helper=@'
internal static class WinAutoScalerVersion
{
    // Velopack sq.version is the authoritative installed version; assembly is the portable fallback.
    public static string Display
    {
        get
        {
            string? version = null;
            try
            {
                string path = System.IO.Path.Combine(System.AppContext.BaseDirectory, "sq.version");
                if (System.IO.File.Exists(path))
                {
                    var xml = System.Xml.Linq.XDocument.Load(path);
                    version = xml.Descendants().FirstOrDefault(e => e.Name.LocalName == "version")?.Value;
                }
            }
            catch { /* Fall back to assembly metadata. */ }
            version ??= System.Reflection.Assembly.GetExecutingAssembly()
                .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                .OfType<System.Reflection.AssemblyInformationalVersionAttribute>()
                .FirstOrDefault()?.InformationalVersion?.Split('+')[0];
            version ??= System.Reflection.Assembly.GetExecutingAssembly().GetName().Version?.ToString(3);
            return "WinAutoScaler " + (string.IsNullOrWhiteSpace(version) ? "versión desconocida" : version);
        }
    }
}
'@
$source=$source+"`r`n"+$helper
# Replace only known string literals; avoid changing arbitrary C# syntax.
$source=$source.Replace('"WinAutoScaler 5.5.5 Preview | "','WinAutoScalerVersion.Display + " | "')
$source=$source.Replace('"WinAutoScaler 5.5.5 Preview\n','WinAutoScalerVersion.Display + "\n')
$source=$source.Replace('"v5.5.5 Preview"','WinAutoScalerVersion.Display')
$source=$source.Replace('"WinAutoScaler 5.5.5 Preview"','WinAutoScalerVersion.Display')
if($source.Contains('WinAutoScaler 5.5.5 Preview') -or $source.Contains('v5.5.5 Preview')) { throw 'Quedan etiquetas fijas no contempladas. Restaurar respaldos y revisar manualmente.' }
$xml=[regex]::Replace($xml,'<Version>[^<]+</Version>','<Version>'+$Version+'</Version>',1)
$buildText=$buildText.Replace("'5.6.0-preview.3'", "'"+$Version+"'")
if(!$buildText.Contains("'"+$Version+"'")){throw 'No se pudo alinear la version del script. Restaurar respaldos.'}
[IO.File]::WriteAllText($tray,$source,$utf8)
[IO.File]::WriteAllText($proj,$xml,$utf8)
[IO.File]::WriteAllText($build,$buildText,$utf8)
Write-Host 'Archivos modificados y respaldados. Revisa las referencias antes de compilar.' -ForegroundColor Green
