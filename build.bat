@echo off
setlocal

set MSBUILD=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe
set OUT=%~dp0output

echo.
echo [1/2] Building Practice Tool DLL...
"%MSBUILD%" "%~dp0src\PracticeTool\HKPracticeTool.csproj" /p:Configuration=Release /v:minimal
if errorlevel 1 (
    echo ERROR: Practice tool DLL build failed.
    pause
    exit /b 1
)

echo.
echo [2/2] Building External Injector Launcher EXE...
"%MSBUILD%" "%~dp0src\Launcher\HKPracticeToolLauncher.csproj" /p:Configuration=Release /v:minimal
if errorlevel 1 (
    echo ERROR: Launcher build failed.
    pause
    exit /b 1
)

echo.
echo ============================================================
echo  BUILD SUCCESSFUL
echo  Output: %OUT%\HKPracticeToolLauncher.exe
echo          %OUT%\HKPracticeTool.dll
echo ============================================================
pause
