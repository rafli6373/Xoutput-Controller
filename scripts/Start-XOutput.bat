@echo off
setlocal
cd /d "%~dp0"

echo Starting XOutput 4.x...

tasklist /FI "IMAGENAME eq XOutput.Server.exe" 2>NUL | find /I "XOutput.Server.exe" >NUL
if errorlevel 1 (
    start "XOutput Server" /D "%~dp0server" /MIN "%~dp0server\XOutput.Server.exe"
    timeout /t 2 /nobreak >NUL
) else (
    echo XOutput.Server.exe is already running.
)

tasklist /FI "IMAGENAME eq XOutput.App.exe" 2>NUL | find /I "XOutput.App.exe" >NUL
if errorlevel 1 (
    start "XOutput Desktop App" /D "%~dp0app" "%~dp0app\XOutput.App.exe"
) else (
    echo XOutput.App.exe is already running.
)

start "" "http://localhost:8000"
exit /b 0
