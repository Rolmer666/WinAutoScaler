@echo off
setlocal
cd /d "%~dp0"
for %%F in (AutoEscala.exe AutoEscalaPro.exe Logo-Dark.png Monitor-Dark.png Portatil-Dark.png) do if not exist "%%F" (echo ERROR: falta %%F. Extrae el ZIP completo. & pause & exit /b 1)
set "DEST=%LOCALAPPDATA%\AutoEscalaPro"
if not exist "%DEST%" mkdir "%DEST%"
taskkill /im AutoEscalaPro.exe /f >nul 2>nul
copy /y *.exe "%DEST%\" >nul || goto fail
copy /y *.png "%DEST%\" >nul || goto fail
copy /y AutoEscala.ico "%DEST%\" >nul || goto fail
start "" "%DEST%\AutoEscalaPro.exe"
echo WinAutoScaler Preview instalado. Perfiles anteriores conservados.
pause
exit /b 0
:fail
echo ERROR al instalar.
pause
exit /b 1
