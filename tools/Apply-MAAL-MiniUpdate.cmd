@echo off
setlocal
title MAAL Mini Updater
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Apply-MAAL-MiniUpdate.ps1"
set "RESULT=%ERRORLEVEL%"
echo.
if "%RESULT%"=="0" (
  echo MAAL update completed successfully.
) else (
  echo Update failed. Your previous files have been preserved where possible.
)
echo.
pause
exit /b %RESULT%
