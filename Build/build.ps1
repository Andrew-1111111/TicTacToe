# Скрипт сборки TicTacToe
# Usage: .\Build\build.ps1

param(
    [string]$Configuration = "Release",
    [string]$OutputDir = "publish"
)

[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$ErrorActionPreference = "Stop"

# Получаем путь к корню проекта
$ScriptRoot = $PSScriptRoot
$ProjectRoot = Split-Path -Parent $ScriptRoot
$ProjectFile = Join-Path $ProjectRoot "TicTacToe.csproj"
$OutputPath = Join-Path $ProjectRoot $OutputDir

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "  TicTacToe - Build Script" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""

# Очистка предыдущих сборок
Write-Host "Очистка предыдущих сборок..." -ForegroundColor Yellow
Push-Location $ProjectRoot
try {
    dotnet clean -c $Configuration
    if (Test-Path $OutputPath) {
        Remove-Item -Path $OutputPath -Recurse -Force
    }
} finally {
    Pop-Location
}

Write-Host "Сборка проекта..." -ForegroundColor Yellow

# Сборка
Push-Location $ProjectRoot
try {
    dotnet build -c $Configuration --no-restore
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Ошибка сборки!" -ForegroundColor Red
        exit 1
    }
} finally {
    Pop-Location
}

# Запуск тестов
Write-Host "Запуск тестов..." -ForegroundColor Yellow
Push-Location $ProjectRoot
try {
    dotnet test --no-build -c $Configuration
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Тесты не прошли!" -ForegroundColor Red
        exit 1
    }
} finally {
    Pop-Location
}

# Публикация
Write-Host "Публикация проекта..." -ForegroundColor Yellow
Push-Location $ProjectRoot
try {
    dotnet publish -c $Configuration -o $OutputPath --no-build
    if ($LASTEXITCODE -ne 0) {
        Write-Host "Ошибка публикации!" -ForegroundColor Red
        exit 1
    }
} finally {
    Pop-Location
}

Write-Host ""
Write-Host "==========================================" -ForegroundColor Green
Write-Host "  Сборка завершена успешно!" -ForegroundColor Green
Write-Host "==========================================" -ForegroundColor Green
Write-Host "Результаты: $OutputPath" -ForegroundColor Green
