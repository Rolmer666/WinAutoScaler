# Validación de WinAutoScaler 5.7.3

[Inicio](../README.md) · [Compilación](DESARROLLO.md) · [Prueba del sensor](USO.md)

## Evidencias del 12 de diciembre de 2026

| Prueba | Resultado y alcance |
| --- | --- |
| Compilación local | SDK .NET 10.0.405 en Windows x64. Se generaron ambas ediciones con Velopack 1.2.161, también tras reorganizar las carpetas. |
| Paquete portable | Se extrajo el ZIP, se compararon los hashes de los archivos y se comprobaron las versiones de ambos ejecutables. |
| Motor | Un argumento desconocido mostró la ayuda. `--list` devolvió dos rutas con el formato esperado. Se mantuvo la escala existente. |
| Bandeja portable | Windows registró el icono antes y después de cerrar Configuración. Su posición visible depende de la bandeja de Windows. |
| Instalador | Velopack reconoció el punto de entrada y generó Setup. El SHA-256 del paquete completo coincidió con el manifiesto. |
| Publicación | [GitHub Actions](https://github.com/Rolmer666/WinAutoScaler/actions/runs/48950918395) completó la publicación del [commit b7e1153](https://github.com/Rolmer666/WinAutoScaler/commit/b7e1153). Se comprobaron los cinco archivos publicados y las cuatro sumas. |

## Pruebas pendientes

| Escenario | Qué comprobar |
| --- | --- |
| Instalación limpia y desinstalación | Abrir Configuración, guardar un perfil, habilitar inicio con Windows y revisar el arranque y la retirada del inicio automático al desinstalar. |
| Migración desde 5.6 Preview 6 | Seguir la [guía de actualización](ACTUALIZACIONES.md). Comprobar versión, reinicio, preferencias y perfiles antes de eliminar la copia de seguridad. |
| Actualización desde 5.7.3 | Al disponer de una versión posterior, probar la consulta, cancelación, descarga, reinicio y recuperación ante una descarga interrumpida. |
| Escalado real | Anotar valores iniciales, probar portátil solo, monitor USB-C y varias pantallas. Comparar porcentajes en Windows y restaurar el estado inicial. |
| Sensor real | Probar lectura, sombra breve, oscuridad persistente y retorno a la luz en Surface Pro 7. Registrar lux, umbrales, espera y tiempo observado. |
| Interfaz | Comprobar contraste, textos y recortes al 100 %, 125 % y 150 % en ambos temas y los cuatro idiomas. |

## Seguimiento técnico

- La lectura ambiental depende de la ventana. Está pendiente llevarla a la bandeja y probar la recuperación ante pérdida de sensor.
- La lógica de [AppearancePolicy.cs](../WinAutoScaler/AppearancePolicy.cs) aún no se usa en [Tray.cs](../WinAutoScaler/Tray.cs). El tercer umbral solar de esa clase no está expuesto como función de la interfaz.
- Queda pendiente comprobar la identificación de perfiles tras reconectar adaptadores y reiniciar Windows.
- Antes de compartir diagnósticos, revisa los identificadores de las pantallas, nombres de usuario y rutas locales. Para reproducir un problema indica edición, versión, Windows, pantallas conectadas, pasos y resultado observado.
