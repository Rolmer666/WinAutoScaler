[CmdletBinding(SupportsShouldProcess)]
param([switch]$Aplicar)
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $PSScriptRoot).Path
$targets=@('_build')
Add-Type -AssemblyName System.IO.Compression.FileSystem
# Keep the originals in dist. Only remove byte-identical build copies.
$known=@{}
$dist=Join-Path $root 'dist'
if(!(Test-Path -LiteralPath $dist -PathType Container)){return}
foreach($package in Get-ChildItem -LiteralPath $dist -Recurse -File){
    if($package.FullName -match '\\Data\\' -or ($package.Attributes -band [IO.FileAttributes]::ReparsePoint)){continue}
    if($package.Extension -notin '.zip','.nupkg','.exe'){continue}
    $known[(Get-FileHash -LiteralPath $package.FullName -Algorithm SHA256).Hash]=$package.FullName
    if($package.Extension -ne '.zip'){continue}
    $zip=[IO.Compression.ZipFile]::OpenRead($package.FullName)
    try {
        foreach($entry in $zip.Entries) {
            if($entry.Name -notin 'AutoEscala.exe','AutoEscalaPro.exe'){continue}
            $stream=$entry.Open()
            try {$known[(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash]=$package.FullName}
            finally {$stream.Dispose()}
        }
    } finally {$zip.Dispose()}
}
function Get-BuildOutputs([string]$folder) {
    foreach($entry in Get-ChildItem -LiteralPath $folder -Force) {
        if($entry.Attributes -band [IO.FileAttributes]::ReparsePoint){continue}
        if($entry.PSIsContainer) {
            if($entry.Name -ne 'Data'){Get-BuildOutputs $entry.FullName}
        } elseif($entry.Extension -in '.exe','.nupkg','.zip') {
            $sha=(Get-FileHash -LiteralPath $entry.FullName -Algorithm SHA256).Hash
            if($known.ContainsKey($sha)){$entry}
        }
    }
}
$total=0
foreach($target in $targets){
    $folder=$root
    foreach($part in $target.Split('/')){
        $folder=Join-Path $folder $part
        if(!(Test-Path -LiteralPath $folder -PathType Container)){break}
        if((Get-Item -LiteralPath $folder -Force).Attributes -band [IO.FileAttributes]::ReparsePoint){
            throw "Enlace inesperado: $folder"
        }
    }
    if(!(Test-Path -LiteralPath $folder -PathType Container)){continue}
    $files=@(Get-BuildOutputs $folder)
    if(!$files.Count){continue}
    $size=($files | Measure-Object Length -Sum).Sum
    $total+=$size
    Write-Output ("{0}  {1:N1} MiB" -f $target,($size/1MB))
    if($Aplicar -and $PSCmdlet.ShouldProcess($folder,"Eliminar $($files.Count) archivos generados")){
        foreach($file in $files){
            $sha=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
            if($known.ContainsKey($sha) -and (Test-Path -LiteralPath $known[$sha] -PathType Leaf)){
                Remove-Item -LiteralPath $file.FullName
            }
        }
    }
}
Write-Output ("Total: {0:N1} MiB" -f ($total/1MB))
if(!$Aplicar){Write-Output 'Solo inventario. Usa -Aplicar para limpiar.'}
