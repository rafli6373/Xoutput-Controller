@echo off
echo Stopping XOutput Server and Desktop App...
taskkill /IM XOutput.App.exe /F >NUL 2>&1
taskkill /IM XOutput.Server.exe /F >NUL 2>&1
echo Done.
timeout /t 2 /nobreak >NUL
exit /b 0
