@echo off
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Run" /v AutoEscalaPro /f >nul 2>nul
taskkill /im AutoEscalaPro.exe /f >nul 2>nul
rmdir /s /q "%LOCALAPPDATA%\AutoEscalaPro"
echo Binarios eliminados. Perfiles conservados.
pause
