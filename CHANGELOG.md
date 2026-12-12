# Historial de WinAutoScaler

## [6.0.2](docs/releases/v6.0.2.md)

- Portable con lanzador WinAutoScaler.exe, instalación automática opcional y reinicio aplazable.
- Configuración por usuario, migración de Data y separación de los ajustes de la edición instalada.
- Verificación SHA-256 y copia de recuperación de la portable antes de actualizar.
- Limpieza opcional de copias de compilación verificadas con LIMPIAR.ps1.

## [6.0.1](docs/releases/v6.0.1.md)

- Se conserva la escala inicial de Windows y se corrige el cierre desde la bandeja.
- Cambios de idioma y perfiles sin volver a abrir la ventana.

- Sensor desde la bandeja, calibración, retardos por sentido, historial y ayudas en cuatro idiomas.
- Perfiles por combinación, restauración de escalas, pausa y transferencia de preferencias.
- Asistente, tarjetas de pantalla, diagnóstico y actualización opcional en segundo plano.
- [Pruebas, límites y recuperación](docs/PRUEBAS-6.md).

### Estructura del proyecto

- Recursos gráficos agrupados en `assets/` y actualizador local integrado en el directorio de la interfaz.
- Proyectos antiguos, parches, instaladores manuales y copias de respaldo retirados de la estructura activa.
- Archivos intermedios de empaquetado en `_build/release/`. La carpeta `dist/` queda reservada para las distribuciones.
- Guías revisadas para usuarios y colaboradores. Se conserva la [nota original de 5.7.3](docs/releases/v5.7.3.md).

## [5.7.3](https://github.com/Rolmer666/WinAutoScaler/releases/tag/v5.7.3) · 12 de diciembre de 2026

- Instalador Velopack y portable x64 a partir del mismo código. Ambas ediciones incluyen el motor, la interfaz y el icono de bandeja.
- Perfiles separados por edición. Inicio con Windows opcional en la instalada.
- Actualización con confirmación desde GitHub o carpeta en la instalada. Descarga manual de ZIP en la portable.
- Publicación automatizada con manifiesto, paquete completo y sumas SHA-256.

## Versiones anteriores

- **5.7.2** fue la base portable local de 5.7.3. Incluía ajustes de la ventana de configuración, simulación y umbrales de luz ambiental.
- [5.6.0 Preview 6](https://github.com/Rolmer666/WinAutoScaler/releases/tag/v5.6.0-preview.6) incorporó el flujo de Velopack y la actualización desde carpeta. Consulta la [migración a 5.7.3](docs/ACTUALIZACIONES.md).
- Las versiones 5.4 y 5.5 pertenecen a la etapa de AutoEscala Pro. Se conservan los nombres de los ejecutables por compatibilidad.
