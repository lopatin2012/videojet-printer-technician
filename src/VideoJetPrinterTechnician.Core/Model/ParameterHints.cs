using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace VideoJetPrinterTechnician.Core.Model
{
    /// <summary>
    /// Формирует понятные подсказки к параметрам: перевод названия, назначение,
    /// тип, диапазон, текущее значение и варианты.
    /// </summary>
    public static class ParameterHints
    {
        private const int MaxHintLength = 1500;

        private static readonly Dictionary<string, string> TopGroups =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Availability", "Доступность принтера и производственной линии: готовность, простои и причины остановок." },
                { "Consumables", "Расходные материалы: чернила, растворитель, риббон, фильтры и их уровни." },
                { "Devices", "Оборудование: печатающие головки, контроллеры, датчики и узлы принтера." },
                { "Imaging", "Изображение: параметры печати, ориентация, разрешение, ширина и качество." },
                { "MachineControl", "Управление машиной: режимы, триггеры и производственные сигналы." },
                { "Operations", "Операции: задания, очереди, запуск и остановка печати." },
                { "Performance", "Производительность: скорость, счётчики, статистика и время циклов." },
                { "System", "Система: сеть, порты, дата и время, обновления и ошибки." },
                { "UserInterfaces", "Интерфейс пользователя: язык, единицы измерения, экран и API." },
                { "Option", "Дополнительные опции, модули и лицензии." },
                { "PackMLState", "Состояние PackML — стандартизированное состояние производственной линии." }
            };

        private static readonly Dictionary<string, string> Phrases =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "print speed", "скорость печати" },
                { "line speed", "скорость линии" },
                { "product speed", "скорость продукта" },
                { "print width", "ширина печати" },
                { "print height", "высота печати" },
                { "print position", "позиция печати" },
                { "print delay", "задержка печати" },
                { "print orientation", "ориентация печати" },
                { "print darkness", "плотность печати" },
                { "print force", "усилие печати" },
                { "print head", "печатающая головка" },
                { "printhead temperature", "температура печатающей головки" },
                { "printhead voltage", "напряжение печатающей головки" },
                { "printhead resistance", "сопротивление печатающей головки" },
                { "printhead width", "ширина печатающей головки" },
                { "power failure", "сбой питания" },
                { "ink level", "уровень чернил" },
                { "ink temperature", "температура чернил" },
                { "ink pressure", "давление чернил" },
                { "ink type", "тип чернил" },
                { "ribbon level", "уровень риббона" },
                { "ribbon tension", "натяжение риббона" },
                { "ribbon width", "ширина риббона" },
                { "ribbon type", "тип риббона" },
                { "ribbon drive", "привод риббона" },
                { "product sensor", "датчик продукта" },
                { "product delay", "задержка продукта" },
                { "encoder profile", "профиль энкодера" },
                { "encoder type", "тип энкодера" },
                { "print queue", "очередь печати" },
                { "job queue", "очередь заданий" },
                { "job allocation", "выделение задания" },
                { "output configuration", "конфигурация выхода" },
                { "input configuration", "конфигурация входов" },
                { "input mapping", "назначение входа" },
                { "output pulse width", "длительность импульса выхода" },
                { "auto deactivate", "автоотключение" },
                { "measurement units", "единицы измерения" },
                { "network port", "сетевой порт" },
                { "ip address", "IP-адрес" },
                { "subnet mask", "маска подсети" },
                { "default gateway", "основной шлюз" },
                { "mac address", "MAC-адрес" },
                { "baud rate", "скорость обмена" },
                { "flow control", "управление потоком" },
                { "data bits", "биты данных" },
                { "stop bits", "стоп-биты" },
                { "print count", "счётчик печати" },
                { "batch count", "счётчик партии" },
                { "total count", "общий счётчик" },
                { "cycle count", "счётчик циклов" },
                { "error state", "состояние ошибки" },
                { "error flags", "флаги ошибок" },
                { "warning state", "состояние предупреждения" },
                { "fault state", "состояние неисправности" },
                { "archive name", "имя архива" },
                { "archive type", "тип архива" },
                { "backup state", "состояние резервного копирования" },
                { "restore state", "состояние восстановления" },
                { "software version", "версия ПО" },
                { "firmware version", "версия прошивки" },
                { "build date", "дата сборки" },
                { "serial number", "серийный номер" },
                { "part number", "номер детали" },
                { "printhead 1", "печатающая головка 1" },
                { "printhead 2", "печатающая головка 2" },
                { "printhead 3", "печатающая головка 3" },
                { "printhead 4", "печатающая головка 4" },
                { "availability", "доступность" },
                { "consumables", "расходные материалы" },
                { "devices", "устройства" },
                { "device", "устройство" },
                { "imaging", "изображение" },
                { "machine control", "управление машиной" },
                { "operations", "операции" },
                { "performance", "производительность" },
                { "system", "система" },
                { "user interfaces", "интерфейсы пользователя" },
                { "option", "опция" },
                { "connection state", "состояние соединения" },
                { "phds", "печатающие головки" },
                { "phd", "печатающая головка" },
                { "ribbon colour", "цвет риббона" },
                { "ribbon color", "цвет риббона" },
                { "power failure detected", "обнаружен сбой питания" },
                { "failure output string", "строка сообщения об ошибке" },
                { "success output string", "строка сообщения об успехе" },
                { "output string", "выходная строка" },
                { "fixed speed printing", "печать с фиксированной скоростью" },
                { "print speed accumulator", "накопитель скорости печати" },
                { "job continuous print registration", "совмещение непрерывной печати задания" },
                { "print sensor debounce time", "время подавления дребезга датчика печати" },
                { "archive file name", "имя файла архива" },
                { "image data serialisation", "сериализация данных изображения" },
                { "image data serialization", "сериализация данных изображения" },
                { "total darkness error", "суммарная ошибка плотности" },
                { "invalid state change", "недопустимое изменение состояния" },
                { "job orientation", "ориентация задания" },
                { "product ids", "идентификаторы продуктов" },
                { "available languages", "доступные языки" },
                { "available locales", "доступные локали" },
                { "text comms", "текстовая связь" },
                { "protocol string", "строка протокола" },
                { "update detect", "обнаружение обновления" },
                { "prompt on", "запрос при" },
                { "prompt exists", "запрос существует" },
                { "prompt on clarity update detect", "запрос при обнаружении обновления CLARiTY" },
                { "print sensor debounce time ms", "время подавления дребезга датчика печати, мс" }
            };

        private static readonly Dictionary<string, string> Words =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "print", "печать" }, { "printing", "печать" }, { "printed", "напечатано" },
                { "printer", "принтер" }, { "printhead", "печатающая головка" }, { "head", "головка" },
                { "ribbon", "риббон" }, { "time", "время" }, { "job", "задание" }, { "image", "изображение" },
                { "position", "позиция" }, { "out", "выход" }, { "output", "выход" }, { "count", "счётчик" },
                { "event", "событие" }, { "evt", "событие" }, { "speed", "скорость" }, { "state", "состояние" },
                { "status", "состояние" }, { "profile", "профиль" }, { "update", "обновление" },
                { "threshold", "порог" }, { "failure", "сбой" }, { "line", "линия" }, { "force", "усилие" },
                { "mode", "режим" }, { "darkness", "плотность" }, { "file", "файл" }, { "test", "тест" },
                { "pixel", "пиксель" }, { "reset", "сброс" }, { "scaler", "масштабирование" },
                { "data", "данные" }, { "setup", "настройка" }, { "queue", "очередь" }, { "number", "номер" },
                { "maximum", "максимум" }, { "max", "макс." }, { "total", "всего" }, { "abort", "прерывание" },
                { "calibration", "калибровка" }, { "allocation", "выделение задания" }, { "last", "последний" },
                { "restore", "восстановление" }, { "low", "низкий" }, { "select", "выбор" }, { "end", "конец" },
                { "set", "установка" }, { "backup", "резервная копия" }, { "date", "дата" },
                { "continuous", "непрерывный" }, { "encoder", "энкодер" }, { "high", "высокий" },
                { "average", "средний" }, { "int", "целое" }, { "network", "сеть" }, { "clone", "клон" },
                { "archive", "архив" }, { "name", "имя" }, { "enabled", "включено" }, { "enable", "включить" },
                { "disable", "отключить" }, { "disabled", "отключено" }, { "ready", "готов" },
                { "new", "новый" }, { "tension", "натяжение" }, { "product", "продукт" },
                { "start", "старт" }, { "id", "идентификатор" }, { "supply", "подача" },
                { "buffer", "буфер" }, { "feed", "подача" }, { "minimum", "минимум" }, { "min", "мин." },
                { "virtual", "виртуальный" }, { "input", "вход" }, { "sensor", "датчик" },
                { "type", "тип" }, { "registration", "совмещение" }, { "user", "пользователь" },
                { "available", "доступный" }, { "availability", "доступность" }, { "complete", "завершено" },
                { "detect", "обнаружение" }, { "usage", "использование" },
                { "temperature", "температура" }, { "string", "строка" }, { "percentage", "процент" },
                { "record", "запись" }, { "width", "ширина" }, { "height", "высота" },
                { "error", "ошибка" }, { "errors", "ошибки" }, { "password", "пароль" },
                { "distance", "расстояние" }, { "active", "активный" }, { "codes", "коды" }, { "code", "код" },
                { "volts", "вольт" }, { "voltage", "напряжение" }, { "dot", "точка" },
                { "config", "конфигурация" }, { "configuration", "конфигурация" }, { "current", "текущий" },
                { "log", "журнал" }, { "database", "база данных" }, { "auto", "авто" },
                { "accumulator", "накопитель" }, { "clear", "очистка" }, { "scan", "сканирование" },
                { "below", "ниже" }, { "fault", "неисправность" }, { "faults", "неисправности" },
                { "fed", "подача" }, { "delay", "задержка" }, { "mask", "маска" }, { "result", "результат" },
                { "create", "создание" }, { "level", "уровень" },
                { "pressure", "давление" }, { "vacuum", "вакуум" }, { "pump", "насос" },
                { "valve", "клапан" }, { "fan", "вентилятор" }, { "motor", "мотор" },
                { "drive", "привод" }, { "brake", "тормоз" }, { "heater", "нагреватель" },
                { "filter", "фильтр" }, { "cartridge", "картридж" }, { "bottle", "бутылка" },
                { "tank", "бак" }, { "reservoir", "резервуар" }, { "waste", "отходы" },
                { "purge", "продувка" }, { "flush", "промывка" }, { "cleaning", "очистка" },
                { "clean", "очистка" }, { "nozzle", "сопло" }, { "drop", "капля" },
                { "charge", "заряд" }, { "deflection", "отклонение" }, { "ground", "земля" },
                { "cable", "кабель" }, { "connector", "разъём" }, { "board", "плата" },
                { "memory", "память" }, { "disk", "диск" }, { "ethernet", "Ethernet" },
                { "address", "адрес" }, { "gateway", "шлюз" }, { "port", "порт" },
                { "protocol", "протокол" }, { "parity", "чётность" }, { "timeout", "таймаут" },
                { "retry", "повтор" }, { "response", "ответ" }, { "request", "запрос" },
                { "command", "команда" }, { "option", "опция" }, { "parameter", "параметр" },
                { "value", "значение" }, { "default", "по умолчанию" }, { "previous", "предыдущий" },
                { "next", "следующий" }, { "first", "первый" }, { "stop", "стоп" },
                { "pause", "пауза" }, { "resume", "продолжить" }, { "running", "работа" },
                { "idle", "ожидание" }, { "busy", "занят" }, { "online", "онлайн" },
                { "offline", "офлайн" }, { "warning", "предупреждение" }, { "info", "информация" },
                { "debug", "отладка" }, { "trace", "трассировка" }, { "trigger", "триггер" },
                { "signal", "сигнал" }, { "clock", "часы" }, { "sync", "синхронизация" },
                { "label", "этикетка" }, { "pack", "упаковка" }, { "batch", "партия" },
                { "graphic", "графика" }, { "barcode", "штрихкод" }, { "text", "текст" },
                { "font", "шрифт" }, { "field", "поле" }, { "template", "шаблон" },
                { "message", "сообщение" }, { "resolution", "разрешение" }, { "orientation", "ориентация" },
                { "rotation", "поворот" }, { "mirror", "зеркало" }, { "invert", "инверсия" },
                { "reverse", "реверс" }, { "offset", "смещение" }, { "scale", "масштаб" },
                { "factor", "коэффициент" }, { "ratio", "соотношение" }, { "volume", "объём" },
                { "amount", "количество" }, { "duration", "длительность" }, { "timer", "таймер" },
                { "shift", "смена" }, { "schedule", "расписание" }, { "source", "источник" },
                { "target", "цель" }, { "remote", "удалённый" }, { "local", "локальный" },
                { "server", "сервер" }, { "client", "клиент" }, { "connection", "соединение" },
                { "connected", "подключено" },
                { "colour", "цвет" }, { "color", "цвет" }, { "detected", "обнаружен" },
                { "language", "язык" }, { "languages", "языки" }, { "locale", "локаль" }, { "locales", "локали" },
                { "serialisation", "сериализация" }, { "serialization", "сериализация" },
                { "comms", "связь" }, { "prompt", "запрос" }, { "exists", "существует" },
                { "debounce", "подавление дребезга" }, { "external", "внешний" }, { "success", "успех" },
                { "invalid", "недопустимый" }, { "change", "изменение" }, { "ids", "идентификаторы" },
                { "information", "информация" }, { "internationalisation", "интернационализация" },
                { "internationalization", "интернационализация" }, { "ms", "мс" },
                { "allowed", "разрешено" }, { "allow", "разрешить" }, { "subset", "подмножество" },
                { "superset", "надмножество" }
            };

        private static readonly Dictionary<string, string> UnitHints =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "NumMs", "миллисекунды" },
                { "NumHmm", "сотые доли миллиметра (0,01 мм)" },
                { "NumTenthsmm", "десятые доли миллиметра (0,1 мм)" },
                { "NumMillimetres", "миллиметры" },
                { "NumMetres", "метры" },
                { "NumPercent", "проценты" },
                { "Num0.1Percent", "десятые доли процента" },
                { "Num0.01Percent", "сотые доли процента" },
                { "Num0.1PercentNo.0", "десятые доли процента" },
                { "Num0.1C", "десятые доли градуса Цельсия" },
                { "Num0.1V", "десятые доли вольта" },
                { "Num0.1KG", "десятые доли килограмма" },
                { "Num0.1KM", "десятые доли километра" },
                { "NumSpeed", "скорость" },
                { "NumMhz", "мегагерцы" },
                { "NumNanomm", "нанометры" },
                { "NumThousandths", "тысячные доли" },
                { "NumPlus1", "значение со смещением на 1" },
                { "Bytes", "байты" },
                { "PasswordMask", "маска пароля" },
                { "ShiftCodes", "коды смен" },
                { "StartOfDay", "начало дня" }
            };

        private static readonly string[] CamelPatterns =
        {
            @"(?<=[a-z])(?=[A-Z])",
            @"(?<=[A-Z])(?=[A-Z][a-z])",
            @"(?<=[a-z])(?=[0-9])",
            @"(?<=[0-9])(?=[A-Za-z])"
        };

        public static string Build(ParameterNode node)
        {
            if (node == null) return string.Empty;
            if (node.IsFolder) return BuildFolder(node);

            var english = GetEnglishName(node);
            var russian = Translate(english);
            var title = FormatTitle(russian, english);
            var builder = new StringBuilder();

            builder.AppendLine(title);
            var group = DescribeGroup(node);
            if (!string.IsNullOrEmpty(group)) builder.AppendLine(group);

            builder.AppendLine("Что делает: " + DescribePurpose(node, english));
            var vendorDescription = ParameterTextCatalog.GetDescription(node.Id);
            if (!string.IsNullOrWhiteSpace(vendorDescription) &&
                !string.Equals(vendorDescription, node.Description, StringComparison.OrdinalIgnoreCase))
            {
                builder.AppendLine("Пояснение (англ.): " + Trim(vendorDescription, 450));
            }
            if (node.IsReadOnly)
            {
                builder.AppendLine("Только чтение: " + (node.ReadOnlyReason ?? "служебный параметр"));
            }

            builder.AppendLine("Тип: " + DescribeType(node));
            builder.AppendLine("Значение: " + Trim(node.DisplayValue ?? node.Value, 280));

            var range = new List<string>();
            if (!string.IsNullOrEmpty(node.Min) && !string.IsNullOrEmpty(node.Max))
            {
                range.Add("диапазон " + node.Min + ".." + node.Max);
            }
            else if (!string.IsNullOrEmpty(node.Min))
            {
                range.Add("минимум " + node.Min);
            }
            else if (!string.IsNullOrEmpty(node.Max))
            {
                range.Add("максимум " + node.Max);
            }
            if (!string.IsNullOrEmpty(node.Default)) range.Add("по умолчанию " + node.Default);
            if (node.Interval > 0) range.Add("шаг " + node.Interval.ToString(CultureInfo.InvariantCulture));
            if (range.Count > 0) builder.AppendLine(string.Join("; ", range));

            var stateType = ParameterValueCodec.GetStateType(node);
            if (!string.IsNullOrEmpty(stateType) &&
                !ParameterValueCodec.IsOutputConfigType(stateType) &&
                !ParameterValueCodec.IsInputConfigType(stateType))
            {
                var options = ValueFormatter.GetStateOptions(stateType);
                if (options.Count > 0)
                {
                    var sample = options.Take(12).Select(o => o.Id.ToString(CultureInfo.InvariantCulture) + " — " + o.DisplayText);
                    var variants = string.Join("; ", sample);
                    if (options.Count > 12) variants += "; …";
                    builder.AppendLine("Варианты: " + variants);
                }
            }

            if (node.Kind == ParameterKind.Numeric && ParameterValueCodec.IsOutputConfigType(stateType))
            {
                builder.AppendLine("Формат: старшие 16 бит — событие активации, младшие 16 бит — событие деактивации.");
            }
            else if (node.Kind == ParameterKind.Numeric && ParameterValueCodec.IsInputConfigType(stateType))
            {
                builder.AppendLine("Формат: каждый байт — назначение одного входа.");
            }

            return Limit(builder.ToString());
        }

        public static string BuildRoot(ArchiveDocument document)
        {
            var parameters = document == null ? 0 : document.AllNodes.Count(n => !n.IsFolder);
            return Limit(
                "Все параметры" + Environment.NewLine +
                "Полное дерево параметров из архива: " + parameters.ToString(CultureInfo.InvariantCulture) + " " +
                Plural(parameters, "параметр", "параметра", "параметров") + "." + Environment.NewLine +
                "Показаны все группы, включая служебные (Consumables, MachineControl, Performance)." + Environment.NewLine +
                "Оригинальное меню CLARiTYConfig может скрывать часть групп в зависимости от модели принтера и режима работы." + Environment.NewLine +
                "Наведите курсор на параметр в таблице, чтобы увидеть пояснение.");
        }

        public static string BuildShort(ParameterNode node)
        {
            if (node == null) return string.Empty;
            var english = GetEnglishName(node);
            var russian = Translate(english);
            var title = FormatTitle(russian, english);
            var group = DescribeGroup(node);
            var builder = new StringBuilder();
            builder.AppendLine(title);
            if (!string.IsNullOrEmpty(group)) builder.AppendLine(group);
            if (node.IsFolder)
            {
                var parameters = node.Descendants().Count(n => !n.IsFolder);
                builder.AppendLine("Содержит: " + parameters.ToString(CultureInfo.InvariantCulture) + " " +
                                   Plural(parameters, "параметр", "параметра", "параметров") + ".");
            }
            else
            {
                builder.AppendLine("Что делает: " + DescribePurpose(node, english));
                builder.AppendLine("Тип: " + DescribeType(node));
                builder.Append("Значение: " + Trim(node.DisplayValue ?? node.Value, 160));
            }
            return Limit(builder.ToString());
        }

        public static string BuildSelection(ParameterNode node)
        {
            if (node == null) return string.Empty;
            var english = GetEnglishName(node);
            var russian = Translate(english);
            var title = FormatTitle(russian, english);
            if (node.IsFolder)
            {
                var parameters = node.Descendants().Count(n => !n.IsFolder);
                return title + "  •  папка, " + parameters.ToString(CultureInfo.InvariantCulture) + " " +
                       Plural(parameters, "параметр", "параметра", "параметров");
            }

            var value = Trim(node.DisplayValue ?? node.Value, 120);
            return title + "  •  " + DescribeType(node) + "  •  значение: " + value;
        }

        public static string GetEnglishName(ParameterNode node)
        {
            if (node == null) return string.Empty;
            var text = ParameterTextCatalog.GetText(node.Id);
            if (!string.IsNullOrWhiteSpace(text)) return text;
            if (string.IsNullOrEmpty(node.Id)) return "Все параметры";
            return Humanize(node.Id);
        }

        public static string Translate(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            var original = text.Trim();
            if (string.Equals(original, "PHds", StringComparison.OrdinalIgnoreCase)) return "Печатающие головки";
            if (string.Equals(original, "PHd", StringComparison.OrdinalIgnoreCase)) return "Печатающая головка";

            var source = Humanize(text);
            if (Phrases.TryGetValue(source, out var exact)) return exact;

            var errorMatch = Regex.Match(source, @"^\(E\s*(\d+)\)\s*(.+)$", RegexOptions.IgnoreCase);
            if (errorMatch.Success)
            {
                var rest = errorMatch.Groups[2].Value;
                var restTranslation = Translate(rest) ?? rest;
                return restTranslation + " (E" + errorMatch.Groups[1].Value + ")";
            }

            if (Regex.IsMatch(source, @"^Output\s+(\d+)\s+Config$", RegexOptions.IgnoreCase))
            {
                return Regex.Replace(source, @"^Output\s+(\d+)\s+Config$", "Конфигурация выхода $1", RegexOptions.IgnoreCase);
            }
            if (Regex.IsMatch(source, @"^Input\s+Mapping\s+(\d+)$", RegexOptions.IgnoreCase))
            {
                return Regex.Replace(source, @"^Input\s+Mapping\s+(\d+)$", "Назначение входа $1", RegexOptions.IgnoreCase);
            }
            var virtualMatch = Regex.Match(source, @"^Virtual\s+(.+)$", RegexOptions.IgnoreCase);
            if (virtualMatch.Success)
            {
                var rest = virtualMatch.Groups[1].Value;
                return "Виртуальный " + (Translate(rest) ?? rest);
            }

            var translated = source;
            foreach (var phrase in Phrases.OrderByDescending(p => p.Key.Length))
            {
                translated = Regex.Replace(
                    translated,
                    @"(?<![A-Za-z0-9])" + Regex.Escape(phrase.Key) + @"(?![A-Za-z0-9])",
                    phrase.Value,
                    RegexOptions.IgnoreCase);
            }

            translated = Regex.Replace(
                translated,
                @"[A-Za-z][A-Za-z0-9']*",
                match => Words.TryGetValue(match.Value, out var word) ? word : match.Value);

            translated = Regex.Replace(translated, @"\s+", " ").Trim();
            return string.Equals(translated, source, StringComparison.OrdinalIgnoreCase) ? null : translated;
        }

        public static string DescribeGroup(ParameterNode node)
        {
            if (node == null) return null;
            var path = node.Path ?? string.Empty;
            if (string.IsNullOrEmpty(path)) return "Корень архива параметров.";

            var rule = PathRules.FirstOrDefault(r => path.StartsWith(r.Prefix, StringComparison.OrdinalIgnoreCase));
            if (rule != null) return rule.Description;

            var segments = path.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            var top = segments[0];
            var description = TopGroups.TryGetValue(top, out var topDescription)
                ? topDescription
                : "Раздел параметров принтера.";

            if (segments.Length > 1)
            {
                var parts = segments.Take(segments.Length - 1)
                    .Select(part => Translate(part) ?? Humanize(part))
                    .Where(part => !string.IsNullOrWhiteSpace(part))
                    .ToArray();
                if (parts.Length > 1)
                {
                    description += " Раздел: " + string.Join(" → ", parts) + ".";
                }
            }

            return description;
        }

        private static string BuildFolder(ParameterNode node)
        {
            var english = GetEnglishName(node);
            var russian = Translate(english);
            var builder = new StringBuilder();
            builder.AppendLine(FormatTitle(russian, english));
            var group = DescribeGroup(node);
            if (!string.IsNullOrEmpty(group)) builder.AppendLine(group);

            var descendants = node.Descendants().ToList();
            var parameters = descendants.Count(n => !n.IsFolder);
            var folders = descendants.Count(n => n.IsFolder);
            builder.AppendLine("Содержит: " + parameters.ToString(CultureInfo.InvariantCulture) + " " +
                               Plural(parameters, "параметр", "параметра", "параметров") + "; вложенных папок: " +
                               folders.ToString(CultureInfo.InvariantCulture) + ".");
            var vendorDescription = ParameterTextCatalog.GetDescription(node.Id);
            if (!string.IsNullOrWhiteSpace(vendorDescription))
            {
                builder.AppendLine("Пояснение (англ.): " + Trim(vendorDescription, 450));
            }
            return Limit(builder.ToString());
        }

        private static string DescribePurpose(ParameterNode node, string english)
        {
            var id = node.Id ?? string.Empty;
            var text = (id + " " + english).ToLowerInvariant();

            if (node.Kind == ParameterKind.Blob || node.Kind == ParameterKind.File || node.Kind == ParameterKind.Unknown)
            {
                return "Служебные двоичные данные или вложенный файл.";
            }
            if (ParameterValueCodec.IsOutputConfigType(ParameterValueCodec.GetStateType(node)) &&
                node.Kind == ParameterKind.Numeric)
            {
                return "Настраивает событие активации и деактивации выхода, а также автоматическое отключение.";
            }
            if (ParameterValueCodec.IsInputConfigType(ParameterValueCodec.GetStateType(node)) &&
                node.Kind == ParameterKind.Numeric)
            {
                return "Задаёт назначение входов принтера: датчики, ошибки, управляющие сигналы.";
            }
            if (id.StartsWith("InputMapping", StringComparison.OrdinalIgnoreCase))
            {
                return "Назначение входа: выбор функции датчика или управляющего сигнала.";
            }
            if (id.IndexOf("MeasurementUnits", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Выбор системы единиц: метрическая или дюймовая.";
            }
            if (id.IndexOf("BaudRate", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Скорость обмена данными последовательного порта.";
            }
            if (id.IndexOf("IPAddress", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "IP-адрес устройства в сети.";
            }
            if (id.IndexOf("SubnetMask", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Маска подсети для сетевого подключения.";
            }
            if (id.IndexOf("DefaultGateway", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Адрес основного шлюза сети.";
            }
            if (id.IndexOf("MACAddress", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Аппаратный MAC-адрес сетевого интерфейса.";
            }
            if (id.IndexOf("Password", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "Пароль или маска доступа к настройкам.";
            }
            if (text.Contains("speed")) return "Скорость выполнения операции или движения.";
            if (text.Contains("temperature") || text.Contains("temp")) return "Температура узла или среды.";
            if (text.Contains("voltage") || text.Contains("volts")) return "Напряжение питания или сигнала.";
            if (text.Contains("pressure")) return "Давление в пневматической или чернильной системе.";
            if (text.Contains("level")) return "Уровень расходного материала или жидкости.";
            if (text.Contains("delay")) return "Задержка срабатывания или выполнения операции.";
            if (text.Contains("offset")) return "Смещение изображения или сигнала.";
            if (text.Contains("position")) return "Позиция узла или изображения.";
            if (text.Contains("width")) return "Ширина изображения, материала или узла.";
            if (text.Contains("height")) return "Высота изображения или узла.";
            if (text.Contains("count")) return "Счётчик событий, отпечатков или циклов.";
            if (text.Contains("threshold")) return "Порог срабатывания или предупреждения.";
            if (text.Contains("force")) return "Усилие прижима или натяжения.";
            if (text.Contains("tension")) return "Натяжение ленты или материала.";
            if (text.Contains("error") || text.Contains("fault") || text.Contains("warning"))
                return "Диагностика: ошибка, неисправность или предупреждение.";
            if (text.Contains("mode")) return "Выбор режима работы узла или принтера.";
            if (text.Contains("state") || text.Contains("status")) return "Текущее состояние узла или принтера.";
            if (text.Contains("config")) return "Настройка конфигурации узла или функции.";
            if (text.Contains("queue")) return "Очередь заданий или изображений.";
            if (text.Contains("job")) return "Параметр задания или управления заданиями.";
            if (text.Contains("port") || text.Contains("network") || text.Contains("address"))
                return "Сетевые настройки или параметры порта.";
            if (text.Contains("archive") || text.Contains("backup") || text.Contains("clone") ||
                text.Contains("restore") || text.Contains("update"))
                return "Обслуживание: архив, резервная копия, клон или обновление.";
            if (text.Contains("sensor") || text.Contains("encoder") || text.Contains("trigger"))
                return "Датчик, энкодер или сигнал синхронизации.";
            if (text.Contains("ribbon") || text.Contains("ink") || text.Contains("consumable"))
                return "Расходные материалы и их параметры.";
            if (text.Contains("printhead") || text.Contains("phd"))
                return "Параметр печатающей головки.";
            if (text.Contains("print")) return "Параметр печати или изображения.";
            if (text.Contains("date") || text.Contains("time")) return "Дата, время или таймер.";
            if (text.Contains("password") || text.Contains("user") || text.Contains("access"))
                return "Доступ пользователя или безопасность.";

            if (node.Kind == ParameterKind.State) return "Выбор одного из вариантов состояния или режима.";
            if (node.Kind == ParameterKind.Numeric) return "Числовая настройка параметра принтера.";
            if (node.Kind == ParameterKind.DateTime) return "Дата и время параметра.";
            if (node.Kind == ParameterKind.String) return "Текстовая настройка параметра.";
            return "Служебный параметр принтера.";
        }

        private static string DescribeType(ParameterNode node)
        {
            var stateType = ParameterValueCodec.GetStateType(node);
            if (node.Kind == ParameterKind.Numeric && ParameterValueCodec.IsOutputConfigType(stateType))
            {
                return stateType + " — маска событий активации/деактивации выхода";
            }
            if (node.Kind == ParameterKind.Numeric && ParameterValueCodec.IsInputConfigType(stateType))
            {
                return stateType + " — байты назначения входов";
            }

            var type = node.TypeLabel ?? "параметр";
            if (!string.IsNullOrEmpty(node.NumericType) && UnitHints.TryGetValue(node.NumericType, out var unit))
            {
                return type + " — " + unit;
            }
            if (node.Kind == ParameterKind.State && !string.IsNullOrEmpty(stateType))
            {
                var count = StateTypeCatalog.GetOptions(stateType).Count;
                return type + (count > 0 ? " — " + count.ToString(CultureInfo.InvariantCulture) + " " +
                    Plural(count, "вариант", "варианта", "вариантов") : string.Empty);
            }
            if (node.Kind == ParameterKind.String && string.Equals(node.StringType, "IPAddress", StringComparison.OrdinalIgnoreCase))
            {
                return type + " — IP-адрес";
            }
            if (node.Kind == ParameterKind.String && !string.IsNullOrEmpty(node.StringType))
            {
                return type + " — " + node.StringType;
            }
            return type;
        }

        private static string FormatTitle(string russian, string english)
        {
            if (string.IsNullOrWhiteSpace(russian)) return english;
            russian = Capitalize(russian);
            if (string.Equals(russian, english, StringComparison.OrdinalIgnoreCase)) return english;
            if (Regex.IsMatch(english, @"^\(E\s*\d+\)", RegexOptions.IgnoreCase) &&
                Regex.IsMatch(russian, @"\(E\s*\d+\)", RegexOptions.IgnoreCase))
            {
                return russian;
            }
            return russian + " (" + english + ")";
        }

        private static string Capitalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            return char.ToUpperInvariant(text[0]) + text.Substring(1);
        }

        private static string Plural(int count, string one, string few, string many)
        {
            var mod100 = Math.Abs(count) % 100;
            var mod10 = Math.Abs(count) % 10;
            if (mod100 >= 11 && mod100 <= 14) return many;
            if (mod10 == 1) return one;
            if (mod10 >= 2 && mod10 <= 4) return few;
            return many;
        }

        private static string Humanize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var result = text.Replace('_', ' ');
            result = result.Replace("CLARiTY", "CLARITY");
            foreach (var pattern in CamelPatterns)
            {
                result = Regex.Replace(result, pattern, " ");
            }
            result = Regex.Replace(result, @"\s+", " ").Trim();
            result = result.Replace("I Ds", "IDs").Replace("P Hds", "PHds");
            result = Regex.Replace(result, @"\bTimems\b", "Time ms", RegexOptions.IgnoreCase);
            result = result.Replace("CLARITY", "CLARiTY");
            return result;
        }

        private static string Trim(string text, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            var normalized = Regex.Replace(text, @"\s+", " ").Trim();
            return normalized.Length <= maxLength ? normalized : normalized.Substring(0, maxLength - 1) + "…";
        }

        private static string Limit(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Length <= MaxHintLength
                ? text.Trim()
                : text.Substring(0, MaxHintLength - 1).TrimEnd() + "…";
        }

        private sealed class PathRule
        {
            public string Prefix { get; }
            public string Description { get; }
            public PathRule(string prefix, string description)
            {
                Prefix = prefix;
                Description = description;
            }
        }

        private static readonly PathRule[] PathRules =
        {
            new PathRule("Devices/PHds/1/OutputConfiguration", "Печатающая головка 1 → выходы: события активации/деактивации и длительность импульсов."),
            new PathRule("Devices/PHds/1/InputConfiguration", "Печатающая головка 1 → входы: назначение датчиков и управляющих сигналов."),
            new PathRule("Devices/PHds/1/Errors", "Печатающая головка 1 → ошибки и неисправности."),
            new PathRule("Devices/PHds/1/Consumables", "Печатающая головка 1 → расходные материалы."),
            new PathRule("Devices/PHds/1/Profiler", "Печатающая головка 1 → профилирование энкодера и движения."),
            new PathRule("Devices/PHds/1", "Печатающая головка 1: параметры конкретной головки."),
            new PathRule("Devices/PHds", "Печатающие головки: параметры головок и их узлов."),
            new PathRule("Devices/InkCab", "Чернильная станция: насосы, клапаны, уровни и датчики."),
            new PathRule("System/TCPIP", "Система → сеть TCP/IP: адрес, маска, шлюз и порты."),
            new PathRule("System/ComPort", "Система → последовательные порты и протоколы связи."),
            new PathRule("System/Errors", "Система → ошибки, журналы и диагностика."),
            new PathRule("UserInterfaces/CLARiTYConfig", "Служебные поля архива CLARiTYConfig."),
            new PathRule("UserInterfaces/CLARiTY", "Интерфейс пользователя CLARiTY: язык, единицы измерения и экран."),
            new PathRule("Option/Expansion", "Дополнительные модули: архивы, клоны и обновления."),
            new PathRule("Imaging", "Изображение: параметры печати, ориентация, разрешение и качество."),
            new PathRule("MachineControl", "Управление машиной: режимы, триггеры и производственные сигналы."),
            new PathRule("Operations", "Операции: задания, очереди, запуск и остановка печати."),
            new PathRule("Performance", "Производительность: скорость, счётчики и статистика."),
            new PathRule("Consumables", "Расходные материалы: чернила, растворитель, риббон и фильтры."),
            new PathRule("Availability", "Доступность принтера и производственной линии.")
        };
    }
}
