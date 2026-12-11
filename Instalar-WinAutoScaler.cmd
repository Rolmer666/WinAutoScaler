@echo off
setlocal
cd /d "%~dp0"
for %%F in (AutoEscala.exe AutoEscalaPro.exe Logo-Dark.png Monitor-Dark.png Portatil-Dark.png) do if not exist "%%F" (echo ERROR: falta %%F & pause & exit /b 1)
set "DEST=%LOCALAPPDATA%\AutoEscalaPro"
set "BACKUP=%LOCALAPPDATA%\WinAutoScaler-Previous"
if exist "%DEST%\AutoEscalaPro.exe" (
 if not exist "%BACKUP%" mkdir "%BACKUP%"
 xcopy "%DEST%\*" "%BACKUP%\" /E /I /Y >nul
 if errorlevel 1 (echo ERROR: copia de seguridad fallida. & pause & exit /b 1)
)
taskkill /im AutoEscalaPro.exe /f >nul 2>nul
if not exist "%DEST%" mkdir "%DEST%"
copy /y "*.exe" "%DEST%\" >nul || goto fail
copy /y "*.png" "%DEST%\" >nul || goto fail
if exist "AutoEscala.ico" copy /y "AutoEscala.ico" "%DEST%\" >nul
if exist "Comprobar-Actualizaciones.ps1" copy /y "Comprobar-Actualizaciones.ps1" "%DEST%\" >nul
start "" "%DEST%\AutoEscalaPro.exe"
echo Instalado. Los perfiles existentes se conservan.
pause
exit /b 0
:fail
echo ERROR durante la copia. Respaldo: %BACKUP%
pause
exit /b 1
