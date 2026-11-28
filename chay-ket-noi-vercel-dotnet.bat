@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0start-vercel-local.ps1"
if errorlevel 1 (
    echo.
    echo Neu backend/tunnel da chay, dung lenh -Resume theo DEPLOY-VERCEL-LOCAL.md.
)
pause
