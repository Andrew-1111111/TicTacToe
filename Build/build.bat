@echo off
REM Скрипт сборки TicTacToe для Windows
REM Usage: Build\build.bat

set CONFIGURATION=Release
set OUTPUT_DIR=publish

echo ==========================================
echo   TicTacToe - Build Script
echo ==========================================
echo.

REM Переходим в корень проекта (на уровень выше от Build)
cd /d "%~dp0.."

echo Очистка предыдущих сборок...
dotnet clean -c %CONFIGURATION%
if exist %OUTPUT_DIR% rmdir /s /q %OUTPUT_DIR%

echo.
echo Сборка проекта...
dotnet build -c %CONFIGURATION% --no-restore
if %ERRORLEVEL% NEQ 0 (
    echo Ошибка сборки!
    exit /b 1
)

echo.
echo Запуск тестов...
dotnet test --no-build -c %CONFIGURATION%
if %ERRORLEVEL% NEQ 0 (
    echo Тесты не прошли!
    exit /b 1
)

echo.
echo Публикация проекта...
dotnet publish -c %CONFIGURATION% -o %OUTPUT_DIR% --no-build
if %ERRORLEVEL% NEQ 0 (
    echo Ошибка публикации!
    exit /b 1
)

echo.
echo ==========================================
echo   Сборка завершена успешно!
echo ==========================================
echo Результаты: %OUTPUT_DIR%
echo.

pause
