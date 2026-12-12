# WinAutoScaler

Gestiona la escala de cada pantalla cuando conectas o desconectas monitores en Windows x64. Configura los perfiles para una o varias pantallas, el tema y los umbrales de luz ambiental desde la bandeja del sistema.

## Descargas

En [Releases](https://github.com/Rolmer666/WinAutoScaler/releases/latest) encontrarás el instalador Setup y el ZIP portable. Usa una edición a la vez. Consulta las [instrucciones y limitaciones de 5.7.3](docs/releases/v5.7.3.md).

## Desarrollo

Los proyectos activos son `AutoEscala/AutoEscala.csproj` y `WinAutoScaler/WinAutoScaler.csproj`. Los proyectos de la raíz pertenecen a la serie anterior.

Con el SDK de .NET 10 en Windows, ejecuta `./COMPILAR.ps1` para crear la carpeta Portable. Para generar ambas ediciones y comprobar las pantallas sin modificar la escala, ejecuta en PowerShell

```powershell
dotnet tool install --global vpk --version 1.2.161
./scripts/build-release.ps1 -TestDisplays
```

Los paquetes y sus sumas SHA-256 quedan en `dist/v<versión>/`. El flujo Windows release publica al subir una etiqueta de versión correspondiente a un commit de main y con notas en `docs/releases/`.

## Archivo histórico de 5.6 Preview 7

Código preparado sobre el Tray.cs recibido. No es una release compilada ni una versión terminada.

## Cambios en Tray.cs
- Prioridad del sensor disponible sobre horario y manual, con fallback a horario/manual.
- Bloqueo del temporizador horario mientras el modo ambiental está activo.
- Umbrales y simulación ampliados hasta 20.000 lux.
- Menú de bandeja con selección claro/oscuro/seguir Windows y estado de Windows, respetando la prioridad ambiental.
- Textos de luz ambiental simplificados.

## Pendientes que NO están terminados
- Tercer umbral solar independiente, histéresis temporal, traducción completa ES/EN/DE/FR.
- Reorganización visual completa de la pestaña ambiental.
- Verificación real del reinicio visible tras actualización.
- Pruebas de rendimiento y compilación Windows.

## Instalación de fuentes
1. Guarda una copia o commit del repositorio actual.
2. Revisa diferencias y sustituye SOLO Tray.cs por el de este paquete.
3. Conserva UpdatePanel.cs y LocalVelopackUpdate.cs de tu repositorio; no están incluidos porque no dispongo de su versión actual.
4. Ajusta el proyecto y el script de compilación a 5.6.0-preview.7 cuando el código compile.
5. Ejecuta GitHub Actions y prueba sin publicar todavía.

La Preview 6 validada en Surface debe mantenerse como respaldo.
