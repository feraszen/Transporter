@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1
if errorlevel 1 (
  echo Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0
  exit /b 1
)
dotnet publish src\Transporter.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -o release\win-x64
if errorlevel 1 exit /b 1
echo Built: release\win-x64\Transporter.exe
