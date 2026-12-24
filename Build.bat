@echo off
chcp 65001 > nul
title Сборка SvarkaLib (.NET 10)

echo === Проверка запущенного RimWorld ===
tasklist /FI "IMAGENAME eq RimWorldWin64.exe" 2>nul | find /I "RimWorldWin64.exe" >nul
if %errorlevel% equ 0 (
    echo [ИНФО] Закрываю RimWorldWin64.exe перед сборкой...
    taskkill /F /IM RimWorldWin64.exe >nul 2>&1
    timeout /t 1 /nobreak >nul
)

set "DOTNET_CMD=dotnet"
if exist "C:\Program Files\dotnet\dotnet.exe" set "DOTNET_CMD=C:\Program Files\dotnet\dotnet.exe"

echo === Сборка SvarkaLib (.NET 10) ===
"%DOTNET_CMD%" build "Source\SvarkaLib.csproj" -c Release --nologo
if %errorlevel% neq 0 (
    echo.
    echo [ОШИБКА] Сборка не удалась! Смотри сообщение выше.
    pause
    exit /b %errorlevel%
)

del /q "1.7\Assemblies\*.pdb" >nul 2>&1
del /q "1.7\Assemblies\*.deps.json" >nul 2>&1

echo.
echo [ГОТОВО] Чистый файл SvarkaLib.dll успешно создан в папке 1.7\Assemblies\
pause
