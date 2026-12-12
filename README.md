# WinAutoScaler

WinAutoScaler ajusta la escala de cada pantalla cuando conectas o desconectas monitores en Windows x64. Por ejemplo, puedes usar el portátil al 125 % cuando trabajas con él solo y al 100 % cuando lo conectas a otra pantalla. Cada monitor tiene su propio perfil.

**[Descargar la última versión en GitHub](https://github.com/Rolmer666/WinAutoScaler/releases/latest)** · [Cambios por versión](CHANGELOG.md) · [Licencia Unlicense](UNLICENSE)

## Elige una edición

Ambas incluyen .NET 10. Cierra la edición anterior desde la bandeja antes de abrir otra.

| Edición | Archivo de la [versión 5.7.3](docs/releases/v5.7.3.md) | Datos y preferencias |
| --- | --- | --- |
| Instalable | [Ejecutar Setup](https://github.com/Rolmer666/WinAutoScaler/releases/download/v5.7.3/WinAutoScaler-5.7.3-Setup.exe) | `%LOCALAPPDATA%\AutoEscalaNative` |
| Portable | [Extraer el ZIP](https://github.com/Rolmer666/WinAutoScaler/releases/download/v5.7.3/WinAutoScaler-5.7.3-Portable-win-x64.zip) y abrir `AutoEscalaPro.exe` | `Data` junto al ejecutable |

La edición instalable permite iniciar con Windows y actualizar con confirmación. La portable se actualiza manualmente. Los ejecutables de la 5.7.3 carecen de firma digital. [Cómo verificar los archivos y actualizar](docs/ACTUALIZACIONES.md).

## Primer uso

1. Abre **Pantallas** y pulsa **Identificar** para reconocer cada monitor.
2. Marca **Gestionar** en las pantallas que quieras controlar. Elige la escala en **Solo** y **Con otras**.
3. Pulsa **Guardar y aplicar**. Comprueba el resultado en la configuración de pantalla de Windows.
4. Cierra Configuración para dejar el escalado activo en la bandeja. Haz doble clic en el icono para volver a abrirla.

**Luz ambiental en 5.7.3** necesita que Configuración permanezca abierta. La sincronización del tema de Windows es experimental. Consulta la [guía de uso y prueba del sensor](docs/USO.md).

## Documentación

- [Pantallas, bandeja, temas y resolución de problemas](docs/USO.md)
- [Instalación, actualización desde 5.6 y copias de seguridad](docs/ACTUALIZACIONES.md)
- [Estructura, compilación y publicación](docs/DESARROLLO.md)
- [Pruebas realizadas y pendientes](docs/PRUEBAS.md)
