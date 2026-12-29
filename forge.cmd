@echo off
setlocal
set "EXE=%~dp0engine\bin\Release\net10.0-windows\forge.exe"
if not exist "%EXE%" dotnet build "%~dp0engine" -c Release -v q --nologo >nul || (echo forge: the engine does not build, run: dotnet build engine -c Release & exit /b 1)
"%EXE%" %*
