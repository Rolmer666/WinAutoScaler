# Desarrollo y publicación

[Inicio](../README.md) · [Pruebas](PRUEBAS.md) · [Historial](../CHANGELOG.md)

## Estructura

| Ruta | Función |
| --- | --- |
| [AutoEscala](../AutoEscala/) | Motor de consola. Enumera las rutas de pantalla y aplica los perfiles habilitados mediante DisplayConfig. |
| [WinAutoScaler](../WinAutoScaler/) | Interfaz Windows Forms, bandeja, sensor y actualización. |
| [AppPaths.cs](../WinAutoScaler/AppPaths.cs) | Archivo compartido por los dos proyectos. Distingue los paquetes Velopack por `current/sq.version` y la portable por `.portable` y determina la carpeta de datos. |
| [assets](../assets/) | Icono y PNG que se copian al mismo nivel que los ejecutables. |
| [COMPILAR.ps1](../COMPILAR.ps1) | Publicación autocontenida de los dos ejecutables para Windows x64. |
| [scripts/build-release.ps1](../scripts/build-release.ps1) | Verificación, empaquetado con Velopack y sumas SHA-256. |
| [windows-build.yml](../.github/workflows/windows-build.yml) | Flujo de integración y publicación de GitHub Actions. |

La versión se define en [WinAutoScaler.csproj](../WinAutoScaler/WinAutoScaler.csproj). El script la pasa también al motor. Conserva los nombres de los ejecutables, el identificador `Rolmer666.WinAutoScaler`, el canal `win-preview` y la carpeta de perfiles para mantener la compatibilidad con las instalaciones existentes.

## Compilar en Windows x64

Usa PowerShell desde la raíz con el SDK de .NET 10. La primera restauración necesita acceso a NuGet. Para una prueba aislada, elige una carpeta nueva.

```powershell
dotnet --list-sdks
./COMPILAR.ps1 -Destination _build/prueba
./_build/prueba/AutoEscala.exe --list
```

Sin `-Destination`, el script escribe en `Portable/` y conserva `Data`. Cierra esa copia antes de recompilar. Al abrir la interfaz se comprueban los perfiles guardados y se pueden aplicar cambios de escala.

| Argumentos del motor | Comportamiento |
| --- | --- |
| `--list` | Enumera pantallas sin modificar la escala. Cada línea de monitor contiene siete campos separados por barras verticales. |
| `--configured` | Aplica los perfiles habilitados. Lo invoca la interfaz. |
| `--auto` | Modo heredado del panel interno. Solicita 125 % con una ruta o 100 % con varias. |
| `--set 100` o `--set 125` | Solicita confirmación para el panel interno. |

## Generar las dos distribuciones

Instala la CLI una vez. Si ya existe, comprueba su versión mediante `dotnet tool list --global`.

```powershell
dotnet tool install --global vpk --version 1.2.161
./scripts/build-release.ps1 -TestDisplays
```

El parámetro opcional `-TestDisplays` requiere una sesión con pantalla activa. Para ensayar sin tocar las distribuciones anteriores, añade `-OutputRoot _build/verified`. El directorio de trabajo de cada ejecución queda en `_build/release/`. Los proyectos generan además `bin/` y `obj/`.

La salida normal en `dist/v<versión>/` contiene cinco archivos. El instalador y el ZIP son para usuarios. Ambos se generan con Velopack. El resultado directo de COMPILAR.ps1 es una carpeta de desarrollo sin actualizador. Para distribuir la portable, usa el ZIP generado por build-release.ps1. El paquete completo y el manifiesto permiten actualizar. El quinto archivo contiene las cuatro sumas SHA-256. La carpeta de empaquetado se crea desde cero para excluir perfiles personales.

## Publicar desde main

1. Actualiza la versión del proyecto, el historial y las notas en `docs/releases/v<versión>.md`. Revisa los enlaces de descarga del README.
2. Ejecuta las [pruebas](PRUEBAS.md). Revisa el contenido del commit, los permisos de distribución de los recursos y la ausencia de datos personales.
3. Integra los cambios en `main` y comprueba la compilación en Actions. Las solicitudes de cambio, los envíos a `main` y las ejecuciones manuales generan artefactos.
4. Cuando la versión esté lista, sube una etiqueta nueva con el formato `v<versión>` sobre ese commit. **La etiqueta publica automáticamente una release pública.** El flujo comprueba que la versión coincide y que el commit pertenece al historial de `main`.
5. Verifica los cinco archivos en GitHub y compara las sumas con las descargas públicas. Comprueba que el cliente anterior detecta la actualización.

El flujo actual publica sin marcar la release como preliminar. Para una prueba interna usa la ejecución manual sin subir etiquetas. La firma de código queda pendiente.

## Limpieza de compilaciones locales

Ejecuta `./LIMPIAR.ps1` desde PowerShell para ver cuánto espacio ocupan los duplicados. Usa `./LIMPIAR.ps1 -Aplicar` para retirar de `_build` únicamente binarios y paquetes que tengan una copia idéntica por SHA-256 en `dist` o dentro de sus ZIP. El script excluye las carpetas `Data`, los símbolos de depuración y las capturas. No elimina versiones únicas ni modifica el historial de Git.
