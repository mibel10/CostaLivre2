@echo off
setlocal
call "%~dp0build.bat" android
set "EC=%ERRORLEVEL%"
pause
exit /b %EC%
