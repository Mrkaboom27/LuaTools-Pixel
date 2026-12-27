@echo off
cd /d "%~dp0"

echo Building LuaTools...
dotnet build src\LuaToolsGui\LuaToolsGui.csproj -c Release

if errorlevel 1 (
    echo.
    echo BUILD FAILED!
    pause
    exit /b 1
)

echo.
echo Build successful! Launching LuaTools...
start "" "src\LuaToolsGui\bin\Release\net8.0-windows\LuaTools.exe"
