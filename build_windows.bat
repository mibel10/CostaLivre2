@echo off
setlocal
call "%~dp0build.bat" windows
set "EC=%ERRORLEVEL%"
pause
exit /b %EC%
