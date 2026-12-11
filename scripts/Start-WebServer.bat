@echo off
setlocal
echo Starting optional XOutput Web Server (for phone/browser Web Gamepad)...
tasklist /FI "IMAGENAME eq XOutput.Server.exe" 2>NUL | find /I "XOutput.Server.exe" >NUL
if errorlevel 1 (
    start "XOutput Server" /D "%~dp0server" /MIN "%~dp0server\XOutput.Server.exe"
    timeout /t 2 /nobreak >NUL
)
start "" "http://localhost:8000"
exit /b 0
