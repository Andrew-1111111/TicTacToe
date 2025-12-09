# Инструкции по сборке

## Быстрый старт

### Windows (PowerShell)

```powershell
# Сборка проекта
.\Build\build.ps1

# Сборка всех версий
.\Build\build-all.ps1
```

### Windows (Batch)

```cmd
Build\build.bat
```

## Что делает скрипт сборки

1. **Очистка** - удаляет предыдущие сборки
2. **Компиляция** - собирает проект в Release режиме
3. **Тестирование** - запускает все unit-тесты
4. **Публикация** - создает готовое к запуску приложение в папке `publish/`

## Результаты сборки

После успешной сборки все файлы будут находиться в папке `publish/`:

```
publish/
├── TicTacToe.dll
├── TicTacToe.exe (если self-contained)
├── appsettings.json
└── [другие зависимости]
```

## Ручная сборка

Если нужно собрать вручную:

```bash
# Очистка
dotnet clean -c Release

# Сборка
dotnet build -c Release

# Тесты
dotnet test -c Release

# Публикация
dotnet publish -c Release -o publish
```

## Self-Contained сборка

Для создания standalone приложения:

```bash
dotnet publish -c Release -r win-x64 -o publish/win-x64 --self-contained true -p:PublishSingleFile=true
```

## Требования

- .NET 9.0 SDK
- PowerShell 5.1+ (для PowerShell скриптов)
