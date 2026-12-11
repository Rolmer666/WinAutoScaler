# WinAutoScaler 5.6 - Integración Velopack pendiente

Este kit genera el ZIP portable y, si `vpk` está instalado, paquetes de instalación Velopack **candidatos**. El empaquetado por sí solo no convierte la aplicación en autoactualizable.

## Antes de publicar un instalador
1. Añadir paquete NuGet `Velopack` al proyecto principal GUI y fijar versión compatible con `vpk`.
2. En el punto de entrada real de `AutoEscalaPro.exe`, invocar `VelopackApp.Build().Run()` al comienzo del método `Main`, antes de crear formularios o tray.
3. Sustituir el actual comprobador ZIP por un gestor `UpdateManager(new GithubSource("https://github.com/Rolmer666/WinAutoScaler", null, prerelease: true))`, solo cuando se haya validado el empaquetado y el canal.
4. Solicitar autorización para descargar e instalar; llamar a `CheckForUpdatesAsync`, `DownloadUpdatesAsync` y `ApplyUpdatesAndRestart` con gestión de errores y cierre seguro.
5. Mantener preferencias fuera de la carpeta `current`, y conservar `AutoEscalaNative` hasta migrar con pruebas.
6. Probar instalación limpia, actualizaciones 5.6.0-preview.1 -> 5.6.0-preview.2, rollback, antivirus, permisos y arranque con Windows.
7. No subir ZIP tradicional como feed Velopack: adjuntar el manifiesto de canal y los paquetes generados por vpk.

## Diferencias de distribución
- Portable: ZIP generado sin instalación; las preferencias **todavía** usan LocalAppData y el proceso no puede coexistir con la versión instalada.
- Instalador: `vpk pack` genera Setup.exe y nupkg; todavía no se garantiza actualización in-app hasta integrar hooks.

## Nota de versiones
El script empaqueta como 5.6.0-preview.1, pero el ensamblado fuente puede seguir indicando 5.5.5 hasta actualizar los proyectos. No etiquetar una release pública 5.6 como estable antes de actualizar versión y probar.
