# WinAutoScaler 6.0.1

## Primera prueba

1. Sal de la versión anterior desde la bandeja. Cerrar solo la ventana deja el proceso activo.
2. Abre `AutoEscalaPro.exe`. Esta copia tiene datos propios. El ZIP y el instalador no llevan preferencias personales.
3. En **Luz ambiental**, comprueba que la simulación está desactivada. La copia extraída parte de 5.000 lux para oscuro, 15.000 para claro y 3 segundos en cada sentido. La calibración inicial del sensor es del 100 %. Ambos permisos para cambiar Windows están desactivados.
4. Cierra Configuración y varía la luz. Consulta los lux pasando el cursor por el icono. Al reabrir, revisa el historial de la sesión. Entre 5.000 y 15.000 lux debe conservar el último tema. Una excursión de menos de 3 segundos debe cancelarse. El indicador de sol comienza a 30.000 lux por defecto y se desactiva si su umbral no supera al claro.
5. Para una prueba repetible activa la simulación y alterna 3.000, 10.000 y 16.000 lux. El deslizador sustituye al sensor y omite la calibración. Desactiva la simulación al terminar. Comprueba el sensor después de apagar la pantalla y de suspender el equipo.

## Pantallas y recuperación

En **General**, elige si quieres guardar ajustes por combinación de pantallas antes de editar las tarjetas. Al cambiar esta opción la ventana permanece abierta. Comprueba la escala actual y la prevista antes de guardar. **Guardar y aplicar** modifica la escala real de Windows. La restauración usa las últimas escalas legibles guardadas antes de un cambio manual y pausa el motor 15 minutos. Si quieres mantenerlas, cambia también los perfiles antes de reanudar.

La exportación incluye perfiles y preferencias de la interfaz. Al importar, se desactivan los permisos para cambiar el tema de Windows. Los ajustes de actualización y el inicio con Windows se administran por separado.

## Actualización

La portable conserva la actualización manual. Para volver a la 5.7.3, sal desde la bandeja y abre la carpeta anterior. No mezcles las carpetas Data. El instalador Velopack comparte la instalación con versiones previas y puede sustituirlas. Usa una instalación de prueba aislada para validar esa ruta. Las comprobaciones en segundo plano son opcionales. En la edición instalada, la instalación automática permite aplazar el reinicio desde la bandeja durante 60 segundos. Si Configuración sigue abierta, el reinicio queda pendiente.

## Evidencias y límites

- Compilación Release x64, comprobaciones de luz simulada, apertura y cierre de la interfaz y enumeración de dos rutas de pantalla sin aplicar escalas. Repetir con `dotnet run --project tests/Smoke -c Release` en Windows.
- ZIP y paquete Velopack verificados por integridad, coincidencia de los dos ejecutables y SHA-256. Sin firma digital.
- Pendientes de validar en hardware el sensor físico de la 6, suspensión, conexión de bases, DPI del 100 al 200 %, rendimiento y batería. Pendientes las pruebas de instalación, recuperación y actualización entre dos compilaciones aisladas. Los canales se filtran mediante la opción de preliminares y usan el manifiesto compatible con 5.7.3. Algunos mensajes de actualización siguen en español.

## English quick start

Quit the previous copy from the tray. Launch AutoEscalaPro.exe from the extracted Portable folder. Check ambient light with Settings closed, then reopen the light history. The extracted test copy uses 5,000 and 15,000 lux with a three-second delay. Windows theme changes are disabled. Saving display profiles changes actual Windows scaling. To return to 5.7.3, quit the test copy and open your previous folder. Keep the two Data directories separate. Use an isolated Windows installation for installer and update testing.
