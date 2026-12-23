@echo off
rem Ashen Depths launcher - double-click to play.
rem Extra arguments are passed through, e.g.  AshenDepths.cmd --simulate 100
setlocal
cd /d "%~dp0"

rem Find dotnet: PATH first, then the standard install location.
set "DOTNET=dotnet"
where dotnet >nul 2>&1
if errorlevel 1 (
    if exist "C:\Program Files\dotnet\dotnet.exe" (
        set "DOTNET=C:\Program Files\dotnet\dotnet.exe"
    ) else (
        echo ERROR: dotnet was not found. Install the .NET 8 SDK from https://dotnet.microsoft.com/download
        pause
        exit /b 1
    )
)

rem Incremental Release build, then play. Always current with the source.
rem Note: no --nologo here - it breaks "--" forwarding of app args on this SDK.
"%DOTNET%" run --project "src\AshenDepths.Cli" -c Release -- %*
if errorlevel 1 (
    echo.
    echo The game exited with an error.
    pause
)
endlocal
