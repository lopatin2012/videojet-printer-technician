# VideoJet Printer Technician

Настольная утилита для обслуживания принтеров VideoJet: просмотр и редактирование параметров, резервное копирование, сравнение конфигураций и подготовка архивов для восстановления.

![Иконка](assets/app-icon-preview.png)

> Сейчас это рабочая демо-версия. Публичный релиз и ZIP-архив ещё не выпускались: сначала доводим редакторы параметров и проверяем на принтерах.

## Возможности

- **Снятие полного конфига по IP/порту** через протокол ZBC2.
- **Прямая запись настроек в принтер по сети** без флешки (перед записью автоматически снимается резервная копия текущих параметров).
- **Резервные копии** с понятными именами и историей.
- **Просмотр и поиск** по дереву параметров.
- **Понятные значения вместо кодов.** Для параметров, у которых в CLARiTY есть список состояний, показываются названия вариантов: 271 тип и 1427 значений из language-файла, включая `NumOutputConfigNPP`, `NumInputConfigZPP`, `NoYes`, `MeasurementUnits`, `RibbonColour` и другие.
- **Подсказки в таблице параметров.** При наведении на параметр показывается примерное русское название, что он делает, тип, текущее значение, диапазон и доступные варианты. В нижней строке отображается информация о выбранном параметре.
- **Специальные редакторы составных значений:**
  - события активации и деактивации выхода (`Output1Config` → `Printer Enters Fault → Printer Leaves Fault`);
  - назначения входов (`InputConfiguration` → `Print Sensor 1`, `Inhibit Print` и т.д.);
  - битовые маски с отметкой отдельных битов.
- **Редактирование** чисел, строк, состояний и даты/времени.
- **Сравнение** двух конфигураций с подсветкой различий и экспортом в CSV.
- **Подготовка USB-архива** для восстановления через меню принтера.
- **Встроенный HTTP-сервис** для автоматизации и запуска по расписанию.
- **Работа в трее** и автозапуск с Windows.

Списки значений взяты из `en.lang.xml` установленной CLARiTYConfig и встроены в сборку. Поэтому подписи вариантов работают и на компьютере без установленной CLARiTYConfig.

В дереве отображается полное содержимое архива. Поэтому видны группы, которых нет в обычном меню CLARiTYConfig (например, `Consumables`, `MachineControl`, `Performance`): принтер действительно возвращает их в архиве, это не дубликаты.

## Быстрый старт

1. Запустите `VideoJetPrinterTechnician.exe`.
2. Откройте готовый архив: `Файл → Открыть` или перетащите файл в окно.
3. Для снятия параметров с принтера:
   - вкладка `Принтер`;
   - укажите IP и порт (обычно `3001`) или нажмите `Найти принтер` — программа просканирует локальную сеть и подставит адрес принтера VideoJet;
   - если указан IP другого устройства с открытым портом `3001`, проверка связи и загрузка сразу сообщат об этом вместо долгого ожидания таймаута;
   - нажмите `Загрузить`.
4. Программа подключится, снимет полный конфиг и сохранит резервную копию в папку архивов.
5. Для прямой записи откройте нужный архив, укажите IP и порт на вкладке `Принтер` и нажмите `Записать в принтер`.
   Программа сначала сохранит резервную копию текущих параметров принтера, затем передаст архив по сети.
6. Для восстановления через USB выберите архив и нажмите `Восстановить (USB)`.
   На принтере: `Tools → Setup → Control → Parameter Archives → Restore Archive`.

По умолчанию архивы хранятся в:

`%USERPROFILE%\Documents\VideoJet Printer Technician Archives`

При первом запуске старые архивы из прежней папки автоматически копируются в новую папку.

## Локальная демонстрация

Готовая сборка для показа лежит в `dist`:

- `dist\VideoJetPrinterTechnician\VideoJetPrinterTechnician.exe` — графическая программа;
- `dist\Service\VideoJetPrinterTechnician.Service.exe` — сервисный режим;
- `dist\start-minimized.cmd` — запуск в трее;
- `dist\start-headless-service.cmd` — headless-сервис;
- `dist\backup-example.cmd` — пример снятия конфига из командной строки.

В `dist` уже могут лежать `ZBC2.dll` и `ZBC2.Interop.dll`. В git и публичные архивы `ZBC2.dll` не попадает: это проприетарный компонент CLARiCOM/Videojet.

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

Записать настройки в принтер:

```powershell
curl -X POST http://127.0.0.1:8099/write ^
  -H "Content-Type: application/json" ^
  -d "{\"host\":\"10.0.0.10\",\"port\":3001,\"archive\":\"C:\\Backups\\Line1\",\"backup\":true}"
```

Перед записью сервис автоматически сохраняет резервную копию текущих параметров принтера (`"backup":false` отключает её).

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
VideoJetPrinterTechnician.Service.exe write --host 10.0.0.10 --port 3001 --archive "C:\Backups\Line 1" --folder "C:\Backups"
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

Скрипт попробует взять файл из установленной CLARiTYConfig. Без `ZBC2.dll` приложение работает с архивами и USB, но снятие и запись параметров по сети недоступны.

### Обновление списков значений

Встроенный каталог можно пересобрать из language-файла установленной CLARiTYConfig:

```powershell
.\tools\extract-state-types.ps1
```

Скрипт читает `en.lang.xml` и обновляет `assets\state-types.xml`. После этого нужно пересобрать решение.

## Ограничения

- Прямая запись параметров по сети передаёт архив целиком; принтер применяет только доступные для записи параметры. Перед записью автоматически сохраняется резервная копия текущего состояния.
- Пароли сохраняются в архиве, но не расшифровываются и не редактируются.
- Для принтера в stopped-режиме сетевой порт может не отвечать — используйте USB-архив или переведите принтер в рабочий режим.

## Структура

```text
src/
  VideoJetPrinterTechnician.Core/        модель параметров, парсер, сравнение, архивы, экспорт, каталог значений
  VideoJetPrinterTechnician.Protocol/    ZBC2-клиент через ZBC2.dll
  VideoJetPrinterTechnician.ServiceHost/ встроенный HTTP API
  VideoJetPrinterTechnician.App/         WinForms-приложение
  VideoJetPrinterTechnician.Service/     CLI-сервис
assets/
  state-types.xml                        встроенный каталог названий состояний
lib/
  ZBC2.Interop.dll                       interop-обёртка для ZBC2
vendor/
  ZBC2.dll                               кладётся локально, в git не входит
docs/
  PROTOCOL.md                            заметки по протоколу ZBC2
```

## Статус

- Снятие полного конфига проверено на рабочем принтере VideoJet (1762 параметра).
- Архивы открываются и сохраняются, сравнение и экспорт работают.
- Встроенный HTTP-сервис проверен: `/health`, `/backup`, `/write`, `/list`, `/restore-usb`.
- Прямая запись параметров по сети проверена на рабочем принтере VideoJet.
- Расшифровка списков значений и специальные редакторы добавлены, идёт проверка на архивах разных моделей.
- Подсказки при наведении переведены на русский в объеме технического глоссария; для служебных параметров без описания в language-файле показывается тип и назначение по названию.
