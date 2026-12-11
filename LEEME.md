# WinAutoScaler 5.6 Preview 6: paquete combinado

Incluye **las dos mejoras**, no son alternativas:

1. **Actualización local:** diálogo adaptable al DPI y tamaño de ventana, ruta visible, validación de carpeta, versión instalada y disponible, mensajes de error y confirmación.
2. **Reinicio tras actualizar:** `OnRestarted` señala a la instancia principal que debe abrir `OpenSettings()` en el hilo de WinForms. No inicia un segundo proceso ni modifica el mutex.

## Aplicar
Extraer el ZIP en una carpeta temporal. Desde PowerShell en la raíz del repositorio:

`powershell.exe -NoProfile -ExecutionPolicy Bypass -File "RUTA_EXTRAIDA\Aplicar-Preview6-Completa.ps1" -Proyecto (Get-Location).Path`

Si copias los dos archivos `.ps1` y `.cs` a la raíz, usa:

`powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Aplicar-Preview6-Completa.ps1`

Compilar primero:

`dotnet publish .\AutoEscalaPro.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o .\dist\v56\gui`

Si compila, empaquetar:

`powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build-WinAutoScaler-5.6.ps1`

## Seguridad y estado
- Crea copias `.bak-preview6-completa` de los cuatro archivos.
- No modifica `Program.cs`, perfiles ni configuraciones del usuario.
- No modifica el arranque normal desde Windows o bandeja.
- La confirmación de instalación inicial es distinta del reinicio tras actualizar. Esta versión mejora **solo el reinicio posterior a una actualización**.
- Código candidato no compilado ni probado en Windows desde este entorno. No publicar hasta validar.
- La versión anterior Preview 5 debe conservarse como respaldo.
