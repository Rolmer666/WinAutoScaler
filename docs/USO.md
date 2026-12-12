# Guía de uso

[Inicio](../README.md) · [Actualizar](ACTUALIZACIONES.md) · [Pruebas](PRUEBAS.md)

## Pantallas y bandeja

Al iniciar, WinAutoScaler lee los perfiles guardados. Cuando Windows notifica un cambio de pantalla, vuelve a comprobar la configuración. **Actualizar monitores** reconstruye la lista de la ventana. **Comprobar ahora**, en la bandeja, ejecuta el motor con los perfiles guardados y puede cambiar la escala.

**Solo** se usa cuando Windows informa de una única ruta de pantalla activa. **Con otras** se usa si hay varias. La elección depende de las rutas activas, incluso cuando solo se gestiona un monitor. En modo duplicado conviene comprobar el resultado en Windows.

| Situación | Qué hacer |
| --- | --- |
| Falta un monitor | Pulsa **Actualizar monitores**. Si cambiaste de puerto o adaptador, comprueba que el perfil sigue asociado a la pantalla correcta. |
| La escala sigue igual | Revisa **Gestionar**, la columna aplicable y el porcentaje admitido por Windows. Guarda y consulta `diagnostico40.txt` si se ha generado. |
| No aparece el icono | Comprueba los iconos ocultos de la bandeja. En la portable extrae el ZIP completo, incluido `AutoEscala.ico`. |
| Quieres dejar de gestionar una pantalla | Desmarca **Gestionar** y guarda. Para volver a otra escala, selecciónala en Windows. |
| Quieres cerrar el programa | Pulsa con el botón derecho en el icono y elige **Salir**. Cerrar la ventana mantiene el motor disponible en la bandeja. |

## Apariencia y horarios

En **Apariencia**, selecciona claro, oscuro o seguimiento del tema de Windows. Puedes activar un horario con dos horas distintas. Si están invertidas, el intervalo claro puede cruzar la medianoche. Para volver al control manual desactiva el horario y el modo ambiental.

La sincronización general con Windows y la sincronización por luz ambiental tienen opciones independientes. Si solo quieres probar el aspecto de la aplicación, deja ambas desactivadas. El cambio global afecta al tema de las aplicaciones y del sistema para el usuario actual.

## Probar la luz ambiental en una Surface Pro 7

1. Anota los ajustes actuales. Deja abierta **Configuración** durante toda la prueba y desactiva la sincronización con Windows.
2. En **Luz ambiental**, desmarca **Activar simulación**, pulsa **Detectar sensor** y activa **Activar tema según luz ambiental**.
3. Comprueba que el estado indica **REAL** y muestra lux. Cambia la iluminación y observa las lecturas. Si no hay lectura válida, desactiva el modo ambiental para recuperar el horario.
4. Ajusta el umbral oscuro por debajo del claro. Al llegar al inferior se solicita el tema oscuro. Al llegar al superior se solicita el claro. Entre ambos se conserva el estado anterior.
5. Prueba una sombra breve y después otra sostenida. El retardo admite de 0 a 120 segundos. La lectura periódica se realiza cada dos segundos, por lo que la transición puede tardar algo más que el retardo elegido.
6. Si quieres probar sin sensor, activa la simulación y mueve el deslizador. Comprueba que el indicador cambia a **SIMULADO**. Desactiva la simulación al terminar para volver al sensor físico.

Los valores adecuados dependen del equipo y de la luz del entorno. El sensor cambia el tema, no el brillo ni la escala de pantalla.

### Limitaciones de 5.7.3

- Al cerrar Configuración se detiene el temporizador ambiental. Los perfiles de pantalla siguen activos.
- Mientras el modo ambiental esté activado, el temporizador del horario queda bloqueado incluso si falla la lectura. La recuperación automática está pendiente.
- La simulación puede afectar al tema de Windows si activas también la sincronización ambiental. La traducción de algunos controles es parcial.
