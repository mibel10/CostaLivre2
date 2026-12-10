@echo off
setlocal
call "%~dp0build.bat" xbox
set "EC=%ERRORLEVEL%"
pause
exit /b %EC%
