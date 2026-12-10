@echo off
setlocal
call "%~dp0build.bat" linux
set "EC=%ERRORLEVEL%"
pause
exit /b %EC%
