@echo off
setlocal
set "APPDATA=%~dp0.nuget-profile"
if not exist "%APPDATA%" mkdir "%APPDATA%" >nul 2>&1
if "%~1"=="" (
    dotnet run --project "%~dp0KampusKaynakRezervasyon.csproj" --no-launch-profile
) else if "%~2"=="" (
    echo Kullanim: calistir.bat baslangic.json komutlar.jsonl 1>&2
    exit /b 2
) else (
    dotnet run --project "%~dp0KampusKaynakRezervasyon.csproj" --no-launch-profile -- "%~f1" "%~f2"
)
endlocal
