# Instalar y actualizar

[Inicio](../README.md) · [Guía de uso](USO.md) · [Archivos de 5.7.3](https://github.com/Rolmer666/WinAutoScaler/releases/tag/v5.7.3)

## Antes de cambiar de versión

Guarda los ajustes y sal desde la bandeja antes de copiar los datos. Conserva una copia de la carpeta completa. Si utilizas el actualizador integrado, vuelve a abrir la aplicación después de hacer la copia.

| Edición | Carpeta que debes conservar |
| --- | --- |
| Instalada | Pega `%LOCALAPPDATA%\AutoEscalaNative` en la barra del Explorador |
| Portable | `Data` dentro de la carpeta que contiene `AutoEscalaPro.exe` |

Los archivos principales son `perfiles.json` (escalas), `ui-preferences-als55.json` (interfaz y sensor) y `update-preferences.json` (actualizaciones). Algunos aparecen al guardar por primera vez. Las dos ediciones mantienen sus datos por separado.

## Instalación nueva

Descarga el archivo que termina en `-Setup.exe` para instalar. En la edición portable, extrae el ZIP completo en una carpeta con permisos de escritura y abre `AutoEscalaPro.exe`. El otro ejecutable, `AutoEscala.exe`, es el motor. Los paquetes de código fuente de GitHub están destinados al desarrollo.

## Desde 5.6.0 Preview 6 instalada

El buscador de la 5.6 espera un archivo llamado `WinAutoScaler-win-x64.zip`. Puede indicar «sin paquete compatible» al detectar la 5.7.3. Para probar la migración local, sigue estos pasos.

1. Descarga [el manifiesto](https://github.com/Rolmer666/WinAutoScaler/releases/download/v5.7.3/releases.win-preview.json) y [el paquete completo](https://github.com/Rolmer666/WinAutoScaler/releases/download/v5.7.3/Rolmer666.WinAutoScaler-5.7.3-win-preview-full.nupkg) en una misma carpeta vacía. Conserva sus nombres y extensiones. Deja el paquete sin extraer.
2. En la 5.6 abre **Probar actualización local Velopack**. Selecciona la carpeta y pulsa **Comprobar carpeta**.
3. Comprueba que se ofrece la 5.7.3 antes de aceptar. Tras el reinicio revisa el título de la ventana y los perfiles.
4. Si el actualizador no reconoce el paquete, cierra la aplicación y utiliza el [instalador de 5.7.3](https://github.com/Rolmer666/WinAutoScaler/releases/download/v5.7.3/WinAutoScaler-5.7.3-Setup.exe). Conserva la copia de datos hasta comprobar la migración.

La compatibilidad se ha revisado en el código. Aún falta probar este recorrido completo en un equipo con la 5.6 instalada.

## Desde 5.7.3

**Instalada.** En **General**, usa **Buscar actualizaciones** y confirma si deseas instalar y reiniciar. Puedes incluir versiones preliminares. La comprobación automática opcional se evalúa al crear el panel si ha pasado más de un día desde la última consulta. Para una actualización sin conexión, usa **Actualizar desde carpeta** con el manifiesto y el paquete de la misma versión. La carpeta puede estar en cualquier ubicación aunque el diálogo mencione una ruta antigua de desarrollo.

**Portable.** Descarga el ZIP, extráelo en una carpeta nueva y cierra la copia anterior. Copia su carpeta `Data` a la nueva ubicación antes de iniciar la nueva versión. El selector de carpeta abre el Explorador. La sustitución de archivos es manual.

## Comprobar la descarga

Descarga `SHA256SUMS.txt` de la misma release. Desde PowerShell, en la carpeta de descargas, compara el resultado con la línea del archivo correspondiente.

```powershell
Get-FileHash -Algorithm SHA256 .\WinAutoScaler-5.7.3-Setup.exe
Get-Content .\SHA256SUMS.txt
```

Si difieren, descarta esa descarga. Las sumas verifican integridad. La 5.7.3 se distribuye sin firma digital. Una compilación local puede tener sumas diferentes a las publicadas.

## Desinstalar

Sal desde la bandeja. Para la instalada, usa **Aplicaciones instaladas** de Windows. Para la portable, guarda una copia de `Data` antes de retirar la carpeta. Si deseas dejar de usar una escala o tema previamente aplicado, ajústalo desde Windows.
