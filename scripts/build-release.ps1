param([switch]$TestDisplays, [string]$OutputRoot = 'dist')
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $version = ([xml](Get-Content WinAutoScaler/WinAutoScaler.csproj -Raw)).Project.PropertyGroup.Version
    if ($env:GITHUB_REF_TYPE -eq 'tag' -and $env:GITHUB_REF_NAME -ne "v$version") {
        throw "Expected tag v$version"
    }
    $work = Join-Path '_build/release' ([guid]::NewGuid().ToString())
    $package = Join-Path $work 'package'
    & ./COMPILAR.ps1 -Destination $package
    $feed = Join-Path $work 'feed'
    $vpk = Join-Path $HOME '.dotnet/tools/vpk.exe'
    & $vpk pack --packId Rolmer666.WinAutoScaler --packVersion $version --packDir $package --mainExe AutoEscalaPro.exe --packTitle WinAutoScaler --outputDir $feed --channel win-preview --runtime win-x64 --icon assets/AutoEscala.ico
    if ($LASTEXITCODE) { throw 'Velopack failed' }
    $zip = Join-Path $feed 'Rolmer666.WinAutoScaler-win-preview-Portable.zip'
    $check = Join-Path $work 'check'
    Expand-Archive $zip $check
    foreach ($required in '.portable','WinAutoScaler.exe','Update.exe','current/sq.version') {
        if (!(Test-Path -LiteralPath (Join-Path $check $required) -PathType Leaf)) { throw "Missing $required" }
    }
    $check = Join-Path $check 'current'
    foreach ($file in Get-ChildItem $package -File) {
        $copy = Join-Path $check $file.Name
        if ((Get-FileHash $file.FullName).Hash -ne (Get-FileHash $copy).Hash) {
            throw "Hash mismatch for $copy"
        }
        if ($file.Extension -eq '.exe' -and $file.VersionInfo.ProductVersion.Split('+')[0] -ne $version) {
            throw "Wrong version for $copy"
        }
    }
    $engine = Join-Path $check 'AutoEscala.exe'
    $usage = & $engine --invalid
    if ($LASTEXITCODE -ne 0 -or !($usage -match '^Uso:')) { throw 'CLI test failed' }
    if ($TestDisplays) {
        $output = & $engine --list
        $rows = @($output -match '^MONITOR\|[^|]+(\|[^|]*){5}$')
        if ($LASTEXITCODE -ne 0 -or !$rows.Count -or $output -notcontains "Rutas activas: $($rows.Count)") {
            throw "Display enumeration failed. $output"
        }
        Write-Host "Displays tested: $($rows.Count)"
    }
    $out = Join-Path $work "v$version"
    New-Item -ItemType Directory $out | Out-Null
    Copy-Item $zip "$out/WinAutoScaler-$version-Portable-win-x64.zip"
    Copy-Item "$feed/Rolmer666.WinAutoScaler-win-preview-Setup.exe" "$out/WinAutoScaler-$version-Setup.exe"
    $manifest = "$feed/releases.win-preview.json"
    $full = (Get-Content $manifest -Raw | ConvertFrom-Json).Assets | Where-Object Type -eq Full
    if ($full.Version -ne $version -or (Get-FileHash "$feed/$($full.FileName)").Hash -ne $full.SHA256) { throw 'Invalid feed' }
    Copy-Item $manifest,"$feed/$($full.FileName)" $out
    Get-ChildItem $out -File | Get-FileHash | ForEach-Object {
        "$($_.Hash)  $(Split-Path $_.Path -Leaf)"
    } | Set-Content "$out/SHA256SUMS.txt" -Encoding ASCII
    New-Item -ItemType Directory -Force -Path $OutputRoot | Out-Null
    Copy-Item $out $OutputRoot -Recurse -Force
    Get-Content "$out/SHA256SUMS.txt"
} finally {
    Pop-Location
}
