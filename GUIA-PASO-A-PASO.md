# Preparar WinAutoScaler 5.6 en el tren

1. Descomprime este ZIP en una carpeta temporal.
2. Copia `Build-WinAutoScaler-5.6.ps1` y `LEEME-PORTABLE.txt` a la raíz local `C:\Users\jav\Documents\GitHub\WinAutoScaler`.
3. Abre PowerShell en esa raíz y ejecuta:

   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build-WinAutoScaler-5.6.ps1 -SkipVelopack

4. Comprueba el ZIP `dist\v56\WinAutoScaler-5.6-Portable-win-x64.zip`.
5. Para probar el empaquetado instalable, instala `vpk` desde el origen oficial (requiere conexión):

   dotnet tool install -g vpk

6. Ejecuta:

   powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\Build-WinAutoScaler-5.6.ps1

7. Revisa `dist\v56\velopack`. NO publiques ni instales sobre la versión funcional sin validar hooks y migración.

No es necesario cambiar la política permanente de PowerShell. No modifica el código del motor.
