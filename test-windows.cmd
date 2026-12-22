@echo off
setlocal
cd /d "%~dp0"
dotnet run --project tests\updates\Transporter.UpdateTests.csproj -c Release
if errorlevel 1 exit /b 1
dotnet run --project tests\Transporter.NativeTests.csproj -c Release
exit /b %errorlevel%
