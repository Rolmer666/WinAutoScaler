# WinAutoScaler | Actualizaciones en General (candidato)

Incluye un panel para consultar GitHub Releases desde la aplicación, con canal estable/beta, búsqueda manual y búsqueda automática opcional (máximo una vez al día mientras se abra General). Permite descargar un ZIP con autorización; **no instala automáticamente** ni altera el motor de escalado.

## Aplicar
1. Extraer este ZIP.
2. Copiar o ejecutar el parche desde PowerShell en la raíz de fuentes de WinAutoScaler:
   `powershell -ExecutionPolicy Bypass -File "RUTA\Aplicar-Actualizaciones.ps1" -Proyecto (Get-Location).Path`
3. Ejecutar `Compilar.cmd` o el workflow de GitHub Actions.
4. Abrir **General → Actualizaciones** y probar primero la consulta manual.

## Límites
- Código fuente no compilado ni probado en Windows desde este entorno.
- La versión base de comparación es 5.5.3; ajustar `InstalledVersion` al actualizar el número de versión del producto.
- La descarga no valida firma ni hash publicado, por lo que debe revisarse antes de instalar.
- La instalación automática y el instalador Velopack quedan pendientes; no es seguro instalar ejecutables directamente desde una descarga sin verificar.
- Los controles del panel están en español; traducciones pendientes.
- Los respaldos de Tray.cs y .csproj se crean antes de modificar.
