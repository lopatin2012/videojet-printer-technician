# VideoJet Printer Technician

Настольная утилита для обслуживания принтеров VideoJet: просмотр и редактирование параметров, резервное копирование, сравнение конфигураций и подготовка архивов для восстановления.

![Иконка](assets/app-icon-preview.png)

## Возможности

- **Снятие полного конфига по IP/порту** через протокол ZBC2.
- **Резервные копии** с понятными именами и историей.
- **Просмотр и поиск** по дереву параметров.
- **Редактирование** чисел, строк, состояний и даты/времени.
- **Сравнение** двух конфигураций с подсветкой различий и экспортом в CSV.
- **Подготовка USB-архива** для восстановления через меню принтера.
- **Встроенный HTTP-сервис** для автоматизации и запуска по расписанию.
- **Работа в трее** и автозапуск с Windows.

## Быстрый старт

1. Запустите `VideoJetPrinterTechnician.exe`.
2. Откройте готовый архив: `Файл → Открыть` или перетащите файл в окно.
3. Для снятия параметров с принтера:
   - вкладка `Принтер`;
   - укажите IP и порт (обычно `3001`);
   - нажмите `Загрузить`.
4. Программа подключится, снимет полный конфиг и сохранит резервную копию в папку архивов.
5. Для восстановления выберите архив и нажмите `Восстановить (USB)`.
   На принтере: `Tools → Setup → Control → Parameter Archives → Restore Archive`.

По умолчанию архивы хранятся в:

`%USERPROFILE%\Documents\VideoJet Printer Technician Archives`

При первом запуске старые архивы из прежней папки автоматически копируются в новую папку.

## Встроенный сервис

`VideoJetPrinterTechnician.exe` сам поднимает локальный HTTP-сервис:

```text
http://127.0.0.1:8099/
```

Проверка:

```powershell
curl http://127.0.0.1:8099/health
```

Снять параметры:

```powershell
curl "http://127.0.0.1:8099/backup?host=10.0.0.10&port=3001&name=Line1"
```

Список архивов:

```powershell
curl http://127.0.0.1:8099/list
```

Подготовить USB:

```powershell
curl -X POST http://127.0.0.1:8099/restore-usb ^
  -H "Content-Type: application/json" ^
  -d "{\"archive\":\"C:\\Backups\\Line1\",\"drive\":\"E:\\\"}"
```

Сервис можно запустить/остановить на вкладке `Сервис`, а порт, интерфейс и API-ключ изменить в `Настройках`.
По умолчанию сервис доступен только с этого компьютера.

### Фоновый режим

```powershell
VideoJetPrinterTechnician.exe --minimized
```

Программа свернётся в трей, сервис продолжит работать. Для автозапуска положите ярлык на `start-minimized.cmd` в:

`%APPDATA%\Microsoft\Windows\Start Menu\Programs\Startup`

### Headless-сервис

```powershell
VideoJetPrinterTechnician.Service.exe serve --port 8099 --bind localhost --folder "C:\Backups"
```

## Сервисный CLI

```powershell
VideoJetPrinterTechnician.Service.exe backup --host 10.0.0.10 --port 3001 --folder "C:\Backups" --name "Line 1"
VideoJetPrinterTechnician.Service.exe list --folder "C:\Backups"
VideoJetPrinterTechnician.Service.exe compare --a "C:\Backups\a" --b "C:\Backups\b" --csv diff.csv
VideoJetPrinterTechnician.Service.exe export --file "C:\Backups\a" --csv params.csv --json params.json
VideoJetPrinterTechnician.Service.exe restore-usb --archive "C:\Backups\a" --drive E:
```

## Сборка

Требования: Windows, .NET Framework 4.8, Visual Studio 2022 Build Tools или .NET SDK.

```powershell
dotnet build .\VideoJetPrinterTechnician.sln -c Release
```

Готовые файлы:

- `src\VideoJetPrinterTechnician.App\bin\Release\net48\VideoJetPrinterTechnician.exe`;
- `src\VideoJetPrinterTechnician.Service\bin\Release\net48\VideoJetPrinterTechnician.Service.exe`.

### ZBC2.dll

Для сетевого режима нужен `ZBC2.dll` — communication-компонент CLARiCOM/Videojet.
Он не входит в репозиторий по условиям лицензии. Положите файл в `vendor\ZBC2.dll`:

```powershell
.\tools\fetch-vendor.ps1
```

Скрипт попробует взять файл из установленной CLARiTYConfig. Без `ZBC2.dll` приложение работает с архивами и USB, но снятие параметров по сети недоступно.

## Ограничения

- Прямая **запись** параметров по сети пока не включена: используется безопасное USB-восстановление.
- Пароли сохраняются в архиве, но не расшифровываются и не редактируются.
- Для принтера в stopped-режиме сетевой порт может не отвечать — используйте USB-архив или переведите принтер в рабочий режим.

## Структура

```text
src/
  VideoJetPrinterTechnician.Core/        модель параметров, парсер, сравнение, архивы, экспорт
  VideoJetPrinterTechnician.Protocol/    ZBC2-клиент через ZBC2.dll
  VideoJetPrinterTechnician.ServiceHost/ встроенный HTTP API
  VideoJetPrinterTechnician.App/         WinForms-приложение
  VideoJetPrinterTechnician.Service/     CLI-сервис
lib/
  ZBC2.Interop.dll           interop-обёртка для ZBC2
vendor/
  ZBC2.dll                   кладётся локально, в git не входит
docs/
  PROTOCOL.md                заметки по протоколу ZBC2
```

## Статус

- Снятие полного конфига проверено на рабочем принтере VideoJet (1762 параметра).
- Архивы открываются и сохраняются, сравнение и экспорт работают.
- Встроенный HTTP-сервис проверен: `/health`, `/backup`, `/list`, `/restore-usb`.
- Прямое сетевое восстановление — следующий этап.

