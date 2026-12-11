# WinAutoScaler 5.5.5 Preview: corrección de General

- General: información y actualizaciones apiladas verticalmente, sin solapamiento ni desplazamiento a la derecha.
- Tarjeta de actualizaciones más ancha, ajustable y con texto de estado multilínea.
- Contraste oscuro/claro conservado y actualización dinámica de colores.
- Versión de interfaz 5.5.5 y comparación con GitHub basada en versión del ensamblado, no constante fija.
- Compilación del motor junto a la interfaz para evitar errores al arrancar.
- Sin cambios en motor DPI, perfiles, sensor ALS ni lógica de actualización.

## Instalación
Extrae este ZIP a una carpeta temporal. En PowerShell, desde la raíz del repositorio local, ejecuta:

`powershell -ExecutionPolicy Bypass -File "RUTA_EXTRAIDA\Aplicar-5.5.5.ps1" -Proyecto (Get-Location).Path`

`powershell -ExecutionPolicy Bypass -File "RUTA_EXTRAIDA\Compilar-5.5.5.ps1" -Proyecto (Get-Location).Path`

Cierra la instancia anterior y prueba `dist\gui\AutoEscalaPro.exe`.

**Estado:** parche de fuentes sin compilación ni prueba en Windows en este entorno. Se crean copias .bak-555. No publica ni hace commit en GitHub.
