# WinAutoScaler 5.6 - Automatización de compilación

## Incluye
- `Build-WinAutoScaler-5.6.ps1`: script corregido para compilar motor e interfaz, generar portable y empaquetar Velopack x64.
- `windows-velopack.yml`: GitHub Actions que genera dos artefactos descargables (portable y Velopack).

## Instalar en repositorio
1. Copia el script a la raíz como `Build-WinAutoScaler-5.6.ps1`.
2. Copia `windows-velopack.yml` a `.github/workflows/windows-velopack.yml`.
3. Antes del commit, verifica que `AutoEscalaPro.csproj` tenga `<Version>5.6.0-preview.6</Version>` y `PackageReference` de Velopack 1.2.161.
4. Ejecuta una prueba local. Si funciona, commit y push. GitHub Actions generará artefactos, pero **no publicará automáticamente** una Release.

## Advertencias
- El script verifica que las versiones coincidan y falla si hay diferencias.
- Los paquetes se generan sin firma digital.
- No se garantiza la apertura visible tras actualizar hasta probar `OnRestarted` en la versión empaquetada.
- La portable sigue compartiendo perfiles de LocalAppData y mutex con la instalable.
- En CI, para generar deltas es necesario disponer de paquetes de versiones anteriores en el directorio de releases; sin ellos puede generarse solo el full.
- No se ha compilado ni probado en Windows desde este entorno.
