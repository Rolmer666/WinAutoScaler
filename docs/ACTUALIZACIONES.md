# Instalar y actualizar

[Inicio](../README.md) · [Guía de uso](USO.md) · [Archivos de 5.7.3](https://github.com/Rolmer666/WinAutoScaler/releases/tag/v5.7.3)

## Antes de cambiar de versión

Guarda los ajustes y sal desde la bandeja antes de copiar los datos. Conserva una copia de la carpeta completa. Si utilizas el actualizador integrado, vuelve a abrir la aplicación después de hacer la copia.

| Edición | Carpeta que debes conservar |
| --- | --- |
| Instalada | Pega `%LOCALAPPDATA%\AutoEscalaNative` en la barra del Explorador |
| Portable hasta 6.0.1 publicada | `Data` junto a `AutoEscalaPro.exe` |
| Portable desde 6.0.2 | `%LOCALAPPDATA%\WinAutoScaler\Portable` |

Los archivos principales son `perfiles.json` (escalas), `ui-preferences-als55.json` (interfaz y sensor) y `update-preferences.json` (actualizaciones). Algunos aparecen al guardar por primera vez. Las dos ediciones mantienen sus datos por separado.

## Instalación nueva

Descarga el archivo que termina en `-Setup.exe` para instalar. En la portable, extrae el ZIP completo en una carpeta con permisos de escritura y abre `WinAutoScaler.exe` desde la raíz. Conserva `.portable`, `Update.exe` y `current`. Los paquetes de código fuente de GitHub están destinados al desarrollo.

## Desde 5.6.0 Preview 6 instalada

El buscador de la 5.6 espera un archivo llamado `WinAutoScaler-win-x64.zip`. Puede indicar «sin paquete compatible» al detectar la 5.7.3. Para probar la migración local, sigue estos pasos.

1. Descarga [el manifiesto](https://github.com/Rolmer666/WinAutoScaler/releases/download/v5.7.3/releases.win-preview.json) y [el paquete completo](https://github.com/Rolmer666/WinAutoScaler/releases/download/v5.7.3/Rolmer666.WinAutoScaler-5.7.3-win-preview-full.nupkg) en una misma carpeta vacía. Conserva sus nombres y extensiones. Deja el paquete sin extraer.
2. En la 5.6 abre **Probar actualización local Velopack**. Selecciona la carpeta y pulsa **Comprobar carpeta**.
3. Comprueba que se ofrece la 5.7.3 antes de aceptar. Tras el reinicio revisa el título de la ventana y los perfiles.
4. Si el actualizador no reconoce el paquete, cierra la aplicación y utiliza el [instalador de 5.7.3](https://github.com/Rolmer666/WinAutoScaler/releases/download/v5.7.3/WinAutoScaler-5.7.3-Setup.exe). Conserva la copia de datos hasta comprobar la migración.

La compatibilidad se ha revisado en el código. Aún falta probar este recorrido completo en un equipo con la 5.6 instalada.

## Desde 5.7.3

**Instalada y portable desde 6.0.2.** En General, activa la comprobación diaria y la instalación automática para que la aplicación descargue las nuevas versiones mientras se ejecuta. Ambas opciones están desactivadas inicialmente. Puedes aplazar el reinicio desde la bandeja. Si Configuración sigue abierta tras 60 segundos, el reinicio queda pendiente. La comprobación manual permite revisar el resultado y confirmar la actualización.

**Portable hasta 6.0.1.** La comprobación diaria avisa de nuevas versiones. Para incorporar el actualizador, cierra la copia anterior desde la bandeja y extrae el ZIP de la 6.0.2 en otra carpeta. Abre `WinAutoScaler.exe` tras copiar los ajustes como se indica a continuación.

**Primera migración al perfil de usuario.** Si usabas la 6.0.1 publicada o una anterior, copia su carpeta `Data` junto al lanzador `WinAutoScaler.exe` antes del primer inicio. La aplicación copia perfiles, preferencias, copias de seguridad y registros conocidos solo si la carpeta de destino no existe. No elimina los originales ni importa ejecutables. En adelante, las copias con este cambio usan los mismos ajustes para el mismo usuario y equipo. La edición instalada mantiene sus datos por separado.

## Comprobar la descarga

Descarga `SHA256SUMS.txt` de la misma release. Desde PowerShell, en la carpeta de descargas, compara el resultado con la línea del archivo correspondiente.

```powershell
Get-FileHash -Algorithm SHA256 .\WinAutoScaler-5.7.3-Setup.exe
Get-Content .\SHA256SUMS.txt
```

Si difieren, descarta esa descarga. Las sumas verifican integridad. La 5.7.3 se distribuye sin firma digital. Una compilación local puede tener sumas diferentes a las publicadas.

## Desinstalar

Sal desde la bandeja. Para la instalada, usa **Aplicaciones instaladas** de Windows. Para la portable, guarda una copia de los datos indicados en la tabla. Eliminar los ejecutables no borra el perfil de usuario. Si deseas dejar de usar una escala o tema previamente aplicado, ajústalo desde Windows.

## Recuperar la portable

La copia anterior se guarda en `%LOCALAPPDATA%\WinAutoScaler\Portable\Recovery\WinAutoScaler-previous.zip`. Cierra la aplicación y extrae el ZIP en una carpeta nueva para volver a esa versión. Los ajustes se conservan aparte. Si falla la descarga, el SHA-256 o el respaldo, no se inicia la sustitución.
