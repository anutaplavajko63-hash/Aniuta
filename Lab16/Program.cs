using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace BikeRentalCsvModule
{
    public static class CsvRentalModule
    {
        public const string Separator = ";";
        public const char SeparatorChar = ';';
        public const int ExpectedColumns = 6;
        public const int MaxRentals = 100;

        public const int StatusActive = 1;
        public const int StatusCompleted = 2;
        public const int StatusOverdue = 3;

        public static int[] RentalIds = new int[MaxRentals];
        public static string[] ClientNames = new string[MaxRentals];
        public static string[] BikeModels = new string[MaxRentals];
        public static DateTime[] RentalDates = new DateTime[MaxRentals];
        public static decimal[] RentalCosts = new decimal[MaxRentals];
        public static int[] RentalStatuses = new int[MaxRentals];
        public static int RentalCount = 0;

        private static readonly string[] AllowedDateFormats =
        {
            "dd.MM.yyyy",
            "yyyy-MM-dd",
            "dd/MM/yyyy"
        };

        public static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            HandleCsvMenu();
        }

        public static void HandleCsvMenu()
        {
            while (true)
            {
                Console.WriteLine();
                Console.WriteLine("=======================================================");
                Console.WriteLine("   ЛАБОРАТОРНА РОБОТА №16 — CSV ТА ОБРОБКА ВИНЯТКІВ");
                Console.WriteLine("=======================================================");
                Console.WriteLine($"Поточна кількість записів у сховищі: {RentalCount}/{MaxRentals}");
                Console.WriteLine($"Роздільник CSV: \"{Separator}\" | Формат дати: dd.MM.yyyy");
                Console.WriteLine("-------------------------------------------------------");
                Console.WriteLine("1. Експортувати записи у CSV-файл");
                Console.WriteLine("2. Імпортувати записи з CSV-файлу (з вибором режиму)");
                Console.WriteLine("3. Переглянути поточні записи у сховищі");
                Console.WriteLine("4. Попередній перегляд вмісту CSV-файлу");
                Console.WriteLine("5. Заповнити тестові записи (включно з комою/лапками)");
                Console.WriteLine("6. Очистити поточне сховище в пам'яті");
                Console.WriteLine("0. Вихід");
                Console.Write("Оберіть дію: ");

                string choice = ReadTrimmedLine();
                if (choice == "0")
                {
                    Console.WriteLine("Завершення роботи.");
                    return;
                }

                switch (choice)
                {
                    case "1":
                        HandleExportOption();
                        break;

                    case "2":
                        HandleImportOption();
                        break;

                    case "3":
                        PrintStoredRentals(
                            RentalIds,
                            ClientNames,
                            BikeModels,
                            RentalDates,
                            RentalCosts,
                            RentalStatuses,
                            RentalCount
                        );
                        break;

                    case "4":
                        HandlePreviewCsvFile();
                        break;

                    case "5":
                        SeedSampleRentals();
                        break;

                    case "6":
                        ClearStorage();
                        break;

                    default:
                        Console.WriteLine("Невідомий пункт меню. Спробуйте ще раз.");
                        break;
                }
            }
        }

        private static string ReadTrimmedLine()
        {
            string? raw = Console.ReadLine();
            if (raw == null)
            {
                return "";
            }
            return raw.Trim();
        }

        private static string ResolveFilePath(string prompt, string defaultFileName)
        {
            Console.Write($"{prompt} (Enter — \"{defaultFileName}\"): ");
            string input = ReadTrimmedLine();
            if (string.IsNullOrWhiteSpace(input))
            {
                return defaultFileName;
            }
            return input;
        }

        private static void HandleExportOption()
        {
            Console.WriteLine();
            Console.WriteLine("--- ЕКСПОРТ ДАНИХ У ФОРМАТ CSV ---");
            string path = ResolveFilePath("Введіть шлях до файлу експорту", "rentals_export.csv");

            Console.Write("Чи включати рядок заголовка стовпців? (1 — так [рекомендовано], 2 — ні): ");
            string headerChoice = ReadTrimmedLine();
            bool includeHeader = headerChoice != "2";

            ExportRentalsToCsv(
                path,
                includeHeader,
                RentalIds,
                ClientNames,
                BikeModels,
                RentalDates,
                RentalCosts,
                RentalStatuses,
                RentalCount
            );
        }

        private static void HandleImportOption()
        {
            Console.WriteLine();
            Console.WriteLine("--- ІМПОРТ ДАНИХ ІЗ ФОРМАТУ CSV ---");
            string path = ResolveFilePath("Введіть шлях до CSV-файлу для імпорту", "rentals_export.csv");

            Console.WriteLine("Оберіть поведінку імпорту перед початком завантаження:");
            Console.WriteLine("  1 — Додати прочитані коректні записи до наявних у сховищі");
            Console.WriteLine("  2 — Замінити все наявне сховище записами з CSV-файлу");
            Console.Write("Ваш вибір (1 або 2): ");

            string modeInput = ReadTrimmedLine();
            if (modeInput != "1" && modeInput != "2")
            {
                Console.WriteLine("Операцію скасовано: обрано некоректний режим імпорту.");
                return;
            }

            bool replaceExisting = (modeInput == "2");
            string modeLabel = replaceExisting ? "ЗАМІНА СХОВИЩА" : "ДОДАВАННЯ ДО НАЯВНИХ";
            Console.WriteLine($"Обраний режим: {modeLabel}");

            ImportRentalsFromCsv(
                path,
                replaceExisting,
                RentalIds,
                ClientNames,
                BikeModels,
                RentalDates,
                RentalCosts,
                RentalStatuses,
                ref RentalCount
            );
        }

        private static void HandlePreviewCsvFile()
        {
            Console.WriteLine();
            Console.WriteLine("--- ПОПЕРЕДНІЙ ПЕРЕГЛЯД CSV-ФАЙЛУ ---");
            string path = ResolveFilePath("Введіть шлях до CSV-файлу", "rentals_export.csv");

            string[] lines;
            try
            {
                lines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"Помилка перегляду: файл \"{path}\" не знайдено.");
                return;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine($"Помилка перегляду: директорію для \"{path}\" не знайдено.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine($"Помилка перегляду: немає прав на читання файлу \"{path}\".");
                return;
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Помилка вводу-виводу під час читання файлу: {ex.Message}");
                Console.WriteLine("Можливо, файл відкритий в іншій програмі (наприклад, Excel).");
                return;
            }

            Console.WriteLine($"Файл: {Path.GetFullPath(path)} | Усього рядків: {lines.Length}");
            Console.WriteLine("-------------------------------------------------------");
            for (int i = 0; i < lines.Length; i++)
            {
                Console.WriteLine($"{i + 1,3}: {lines[i]}");
            }
            Console.WriteLine("-------------------------------------------------------");
        }

        private static void SeedSampleRentals()
        {
            RentalCount = 0;

            AddRecordInternal(
                101,
                "Коваленко Олена",
                "Cube Aim SLX",
                new DateTime(2026, 10, 28),
                450.00m,
                StatusActive
            );

            AddRecordInternal(
                102,
                "Бондар Максим",
                "Trek Marlin 7, 29\" (прокатний)",
                new DateTime(2026, 10, 29),
                620.50m,
                StatusActive
            );

            AddRecordInternal(
                103,
                "Мельник Софія, клієнт VIP",
                "Giant Talon \"Sport\"",
                new DateTime(2026, 10, 30),
                380.00m,
                StatusCompleted
            );

            AddRecordInternal(
                104,
                "Ткаченко Андрій",
                "Scott Aspect 940",
                new DateTime(2026, 11, 01),
                790.25m,
                StatusOverdue
            );

            Console.WriteLine($"Завантажено тестові записи у сховище. Поточна кількість: {RentalCount}/{MaxRentals}.");
        }

        private static void ClearStorage()
        {
            for (int i = 0; i < RentalCount; i++)
            {
                RentalIds[i] = 0;
                ClientNames[i] = "";
                BikeModels[i] = "";
                RentalDates[i] = DateTime.MinValue;
                RentalCosts[i] = 0m;
                RentalStatuses[i] = 0;
            }
            RentalCount = 0;
            Console.WriteLine("Сховище оренд очищено (0 записів).");
        }

        private static bool AddRecordInternal(
            int id,
            string client,
            string bike,
            DateTime date,
            decimal cost,
            int status)
        {
            if (RentalCount >= MaxRentals)
            {
                return false;
            }

            RentalIds[RentalCount] = id;
            ClientNames[RentalCount] = client;
            BikeModels[RentalCount] = bike;
            RentalDates[RentalCount] = date;
            RentalCosts[RentalCount] = cost;
            RentalStatuses[RentalCount] = status;
            RentalCount++;
            return true;
        }

        public static void PrintStoredRentals(
            int[] ids,
            string[] clients,
            string[] bikes,
            DateTime[] dates,
            decimal[] costs,
            int[] statuses,
            int count)
        {
            Console.WriteLine();
            Console.WriteLine("=== ПОТОЧНІ ЗАПИСИ У СХОВИЩІ ===");
            if (count <= 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int safeCount = count > ids.Length ? ids.Length : count;
            for (int i = 0; i < safeCount; i++)
            {
                string statusText = GetStatusName(statuses[i]);
                string formattedDate = dates[i].ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                string formattedCost = costs[i].ToString("F2", CultureInfo.InvariantCulture);

                Console.WriteLine(
                    $"[{i + 1}] ID={ids[i]} | Клієнт=\"{clients[i]}\" | Велосипед=\"{bikes[i]}\" | " +
                    $"Дата={formattedDate} | Вартість={formattedCost} | Статус={statusText} ({statuses[i]})"
                );
            }
        }

        private static string GetStatusName(int status)
        {
            switch (status)
            {
                case StatusActive:
                    return "Активна";
                case StatusCompleted:
                    return "Завершена";
                case StatusOverdue:
                    return "Прострочена";
                default:
                    return "Невідомий";
            }
        }

        private static bool ContainsId(int[] ids, int upperBound, int targetId)
        {
            for (int i = 0; i < upperBound; i++)
            {
                if (ids[i] == targetId)
                {
                    return true;
                }
            }
            return false;
        }

        public static string Escape(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            string nonNullValue = value!;
            bool hasSeparator = nonNullValue.Contains(Separator);
            bool hasQuotes = nonNullValue.Contains("\"");
            bool hasNewLine = nonNullValue.Contains("\n") || nonNullValue.Contains("\r");

            if (!hasSeparator && !hasQuotes && !hasNewLine)
            {
                return nonNullValue;
            }

            string escapedInnerQuotes = nonNullValue.Replace("\"", "\"\"");
            return "\"" + escapedInnerQuotes + "\"";
        }

        private static string BuildCsvRow(
            int id,
            string? client,
            string? bike,
            DateTime date,
            decimal cost,
            int status)
        {
            string[] rowFields = new string[ExpectedColumns];
            rowFields[0] = id.ToString(CultureInfo.InvariantCulture);
            rowFields[1] = Escape(client);
            rowFields[2] = Escape(bike);
            rowFields[3] = date.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            rowFields[4] = cost.ToString("F2", CultureInfo.InvariantCulture);
            rowFields[5] = status.ToString(CultureInfo.InvariantCulture);

            return string.Join(Separator, rowFields);
        }

        private static string BuildCsvHeader()
        {
            string[] headers =
            {
                "Номер",
                "Клієнт",
                "Велосипед",
                "Дата",
                "Вартість",
                "Статус"
            };
            return string.Join(Separator, headers);
        }

        public static void ExportRentalsToCsv(
            string path,
            bool includeHeader,
            int[] ids,
            string[] clients,
            string[] bikes,
            DateTime[] dates,
            decimal[] costs,
            int[] statuses,
            int count)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                Console.WriteLine("Помилка експорту: шлях до файлу не може бути порожнім.");
                return;
            }

            int safeCount = count;
            if (safeCount < 0)
            {
                safeCount = 0;
            }
            if (safeCount > ids.Length)
            {
                safeCount = ids.Length;
            }

            int totalOutputLines = includeHeader ? (safeCount + 1) : safeCount;
            string[] outputLines = new string[totalOutputLines];

            int lineIndex = 0;
            if (includeHeader)
            {
                outputLines[lineIndex] = BuildCsvHeader();
                lineIndex++;
            }

            for (int i = 0; i < safeCount; i++)
            {
                outputLines[lineIndex] = BuildCsvRow(
                    ids[i],
                    clients[i],
                    bikes[i],
                    dates[i],
                    costs[i],
                    statuses[i]
                );
                lineIndex++;
            }

            try
            {
                File.WriteAllLines(path, outputLines, new UTF8Encoding(false));
                Console.WriteLine("Експорт у CSV виконано успішно.");
                Console.WriteLine($"Вивантажено записів прокату: {safeCount}");
                Console.WriteLine($"Усього рядків записано у файл (разом із заголовком): {totalOutputLines}");
                Console.WriteLine($"Повний шлях до файлу: {Path.GetFullPath(path)}");
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine("Помилка експорту: цільова директорія не існує.");
                Console.WriteLine($"Перевірте шлях: \"{path}\".");
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine("Помилка експорту: відмовлено у доступі на запис.");
                Console.WriteLine($"Перевірте права доступу до файлу або каталогу: \"{path}\".");
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Помилка вводу-виводу під час збереження CSV: {ex.Message}");
                Console.WriteLine("Можливо, файл зараз відкритий у програмі Excel або LibreOffice.");
            }
        }

        private static bool TryParseCsvLine(
            string line,
            out string[] parsedFields,
            out string errorReason)
        {
            parsedFields = new string[ExpectedColumns];
            errorReason = "";

            if (line == null)
            {
                errorReason = "рядок має значення null";
                return false;
            }

            int bufferCapacity = ExpectedColumns + 32;
            string[] rawBuffer = new string[bufferCapacity];
            int fieldCount = 0;

            StringBuilder fieldBuilder = new StringBuilder();
            bool insideQuotes = false;
            bool fieldWasQuoted = false;

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];

                if (insideQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            fieldBuilder.Append('"');
                            i++;
                        }
                        else
                        {
                            insideQuotes = false;
                        }
                    }
                    else
                    {
                        fieldBuilder.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"')
                    {
                        if (fieldBuilder.Length == 0 && !fieldWasQuoted)
                        {
                            insideQuotes = true;
                            fieldWasQuoted = true;
                        }
                        else
                        {
                            errorReason = $"некоректне розташування лапок у полі {fieldCount + 1}";
                            return false;
                        }
                    }
                    else if (ch == SeparatorChar)
                    {
                        if (fieldCount >= bufferCapacity)
                        {
                            errorReason = $"перевищено ліміт полів у рядку (понад {bufferCapacity})";
                            return false;
                        }

                        string valueText = fieldWasQuoted
                            ? fieldBuilder.ToString()
                            : fieldBuilder.ToString().Trim();

                        rawBuffer[fieldCount] = valueText;
                        fieldCount++;
                        fieldBuilder.Clear();
                        fieldWasQuoted = false;
                    }
                    else
                    {
                        fieldBuilder.Append(ch);
                    }
                }
            }

            if (insideQuotes)
            {
                errorReason = "незакриті подвійні лапки у рядку";
                return false;
            }

            if (fieldCount >= bufferCapacity)
            {
                errorReason = $"перевищено ліміт полів у рядку (понад {bufferCapacity})";
                return false;
            }

            string lastValueText = fieldWasQuoted
                ? fieldBuilder.ToString()
                : fieldBuilder.ToString().Trim();

            rawBuffer[fieldCount] = lastValueText;
            fieldCount++;

            if (fieldCount != ExpectedColumns)
            {
                errorReason = $"кількість полів {fieldCount} замість {ExpectedColumns}";
                return false;
            }

            for (int i = 0; i < ExpectedColumns; i++)
            {
                parsedFields[i] = rawBuffer[i];
            }

            return true;
        }

        private static bool IsHeaderLine(string firstLine)
        {
            if (string.IsNullOrWhiteSpace(firstLine))
            {
                return false;
            }

            string[] fields;
            string reason;
            if (TryParseCsvLine(firstLine, out fields, out reason))
            {
                bool isNumber = int.TryParse(
                    fields[0].Trim(),
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out _
                );
                return !isNumber;
            }

            int sepIndex = firstLine.IndexOf(SeparatorChar);
            string firstToken = sepIndex >= 0
                ? firstLine.Substring(0, sepIndex)
                : firstLine;

            firstToken = firstToken.Trim().Trim('"');
            bool tokenIsNumber = int.TryParse(
                firstToken,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out _
            );
            return !tokenIsNumber;
        }

        private static bool TryValidateRentalRecord(
            string[] fields,
            int lineNumber,
            out int id,
            out string client,
            out string bike,
            out DateTime date,
            out decimal cost,
            out int status,
            out string validationError)
        {
            id = 0;
            client = "";
            bike = "";
            date = DateTime.MinValue;
            cost = 0m;
            status = 0;
            validationError = "";

            string rawId = fields[0].Trim();
            if (!int.TryParse(rawId, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedId))
            {
                validationError = $"поле \"Номер\" (\"{rawId}\") не є цілим числом";
                return false;
            }
            if (parsedId <= 0)
            {
                validationError = $"поле \"Номер\" ({parsedId}) має бути додатним числом (> 0)";
                return false;
            }

            string rawClient = fields[1].Trim();
            if (string.IsNullOrWhiteSpace(rawClient))
            {
                validationError = "порожнє поле \"Клієнт\"";
                return false;
            }

            string rawBike = fields[2].Trim();
            if (string.IsNullOrWhiteSpace(rawBike))
            {
                validationError = "порожнє поле \"Велосипед\"";
                return false;
            }

            string rawDate = fields[3].Trim();
            if (!DateTime.TryParseExact(
                    rawDate,
                    AllowedDateFormats,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out DateTime parsedDate))
            {
                validationError = $"дата \"{rawDate}\" некоректна або не існує (очікується дд.ММ.рррр)";
                return false;
            }

            string rawCost = fields[4].Trim();
            if (!decimal.TryParse(
                    rawCost,
                    NumberStyles.Float | NumberStyles.AllowThousands,
                    CultureInfo.InvariantCulture,
                    out decimal parsedCost))
            {
                validationError = $"вартість \"{rawCost}\" не є коректним числом";
                return false;
            }
            if (parsedCost < 0m)
            {
                validationError = $"вартість ({parsedCost.ToString("F2", CultureInfo.InvariantCulture)}) не може бути від'ємною";
                return false;
            }

            string rawStatus = fields[5].Trim();
            if (!int.TryParse(rawStatus, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedStatus))
            {
                validationError = $"статус \"{rawStatus}\" не є цілим числом";
                return false;
            }
            if (parsedStatus < StatusActive || parsedStatus > StatusOverdue)
            {
                validationError = $"статус {parsedStatus} поза допустимим діапазоном (1..3)";
                return false;
            }

            id = parsedId;
            client = rawClient;
            bike = rawBike;
            date = parsedDate;
            cost = parsedCost;
            status = parsedStatus;
            return true;
        }

        public static void ImportRentalsFromCsv(
            string path,
            bool replaceExisting,
            int[] ids,
            string[] clients,
            string[] bikes,
            DateTime[] dates,
            decimal[] costs,
            int[] statuses,
            ref int currentCount)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                Console.WriteLine("Помилка імпорту: шлях до файлу не вказано.");
                return;
            }

            string[] fileLines;
            try
            {
                fileLines = File.ReadAllLines(path, Encoding.UTF8);
            }
            catch (FileNotFoundException)
            {
                Console.WriteLine($"Помилка імпорту: файл \"{path}\" не знайдено.");
                return;
            }
            catch (DirectoryNotFoundException)
            {
                Console.WriteLine($"Помилка імпорту: папку для файлу \"{path}\" не знайдено.");
                return;
            }
            catch (UnauthorizedAccessException)
            {
                Console.WriteLine($"Помилка імпорту: недостатньо прав доступу для читання \"{path}\".");
                return;
            }
            catch (IOException ex)
            {
                Console.WriteLine($"Помилка вводу-виводу під час читання CSV: {ex.Message}");
                Console.WriteLine("Можливо, файл відкритий у програмі Excel або LibreOffice.");
                return;
            }

            int readLinesCount = fileLines.Length;
            if (readLinesCount == 0)
            {
                Console.WriteLine();
                Console.WriteLine("=== ЗВІТ ПРО ІМПОРТ CSV ===");
                Console.WriteLine("Прочитано рядків: 0");
                Console.WriteLine("Прийнято: 0");
                Console.WriteLine("Відкинуто: 0");
                Console.WriteLine("Файл порожній — записів не завантажено.");
                return;
            }

            int[] candidateIds = new int[readLinesCount];
            string[] candidateClients = new string[readLinesCount];
            string[] candidateBikes = new string[readLinesCount];
            DateTime[] candidateDates = new DateTime[readLinesCount];
            decimal[] candidateCosts = new decimal[readLinesCount];
            int[] candidateStatuses = new int[readLinesCount];
            int candidateCount = 0;

            string[] rejectedMessages = new string[readLinesCount];
            int rejectedCount = 0;

            int rejectedBlankOrSyntax = 0;
            int rejectedWrongColumnCount = 0;
            int rejectedInvalidData = 0;
            int rejectedDuplicateId = 0;

            int startRowIndex = 0;
            bool skippedHeader = false;
            if (IsHeaderLine(fileLines[0]))
            {
                startRowIndex = 1;
                skippedHeader = true;
            }

            for (int i = startRowIndex; i < readLinesCount; i++)
            {
                int lineNumber = i + 1;
                string currentLine = fileLines[i];

                if (string.IsNullOrWhiteSpace(currentLine))
                {
                    rejectedBlankOrSyntax++;
                    rejectedMessages[rejectedCount++] = $"рядок {lineNumber}: порожній рядок";
                    continue;
                }

                string[] fields;
                string parseError;
                if (!TryParseCsvLine(currentLine, out fields, out parseError))
                {
                    if (parseError.StartsWith("кількість полів"))
                    {
                        rejectedWrongColumnCount++;
                    }
                    else
                    {
                        rejectedBlankOrSyntax++;
                    }
                    rejectedMessages[rejectedCount++] = $"рядок {lineNumber}: {parseError}";
                    continue;
                }

                int id;
                string client;
                string bike;
                DateTime date;
                decimal cost;
                int status;
                string validationError;

                if (!TryValidateRentalRecord(
                        fields,
                        lineNumber,
                        out id,
                        out client,
                        out bike,
                        out date,
                        out cost,
                        out status,
                        out validationError))
                {
                    rejectedInvalidData++;
                    rejectedMessages[rejectedCount++] = $"рядок {lineNumber}: {validationError}";
                    continue;
                }

                if (ContainsId(candidateIds, candidateCount, id))
                {
                    rejectedDuplicateId++;
                    rejectedMessages[rejectedCount++] = $"рядок {lineNumber}: дублюючий номер запису ID={id} у файлі";
                    continue;
                }

                if (!replaceExisting && ContainsId(ids, currentCount, id))
                {
                    rejectedDuplicateId++;
                    rejectedMessages[rejectedCount++] = $"рядок {lineNumber}: номер запису ID={id} вже існує у сховищі";
                    continue;
                }

                candidateIds[candidateCount] = id;
                candidateClients[candidateCount] = client;
                candidateBikes[candidateCount] = bike;
                candidateDates[candidateCount] = date;
                candidateCosts[candidateCount] = cost;
                candidateStatuses[candidateCount] = status;
                candidateCount++;
            }

            int capacity = ids.Length;
            int existingBaseCount = replaceExisting ? 0 : currentCount;
            if (existingBaseCount < 0)
            {
                existingBaseCount = 0;
            }
            if (existingBaseCount > capacity)
            {
                existingBaseCount = capacity;
            }

            int availableSlots = capacity - existingBaseCount;
            int acceptedCount = candidateCount <= availableSlots ? candidateCount : availableSlots;
            int overflowCount = candidateCount - acceptedCount;

            if (replaceExisting)
            {
                for (int i = 0; i < currentCount; i++)
                {
                    ids[i] = 0;
                    clients[i] = "";
                    bikes[i] = "";
                    dates[i] = DateTime.MinValue;
                    costs[i] = 0m;
                    statuses[i] = 0;
                }
                currentCount = 0;
            }

            for (int i = 0; i < acceptedCount; i++)
            {
                int writeIndex = currentCount + i;
                ids[writeIndex] = candidateIds[i];
                clients[writeIndex] = candidateClients[i];
                bikes[writeIndex] = candidateBikes[i];
                dates[writeIndex] = candidateDates[i];
                costs[writeIndex] = candidateCosts[i];
                statuses[writeIndex] = candidateStatuses[i];
            }
            currentCount += acceptedCount;

            Console.WriteLine();
            Console.WriteLine("=======================================================");
            Console.WriteLine("                  ЗВІТ ПРО ІМПОРТ CSV");
            Console.WriteLine("=======================================================");
            Console.WriteLine($"Файл:               {Path.GetFullPath(path)}");
            Console.WriteLine($"Режим:              {(replaceExisting ? "Заміна всього сховища" : "Додавання до наявних")}");
            Console.WriteLine($"Заголовок пропущено: {(skippedHeader ? "Так (рядок 1)" : "Ні")}");
            Console.WriteLine($"Прочитано рядків:   {readLinesCount}");
            Console.WriteLine($"Прийнято записів:   {acceptedCount}");
            Console.WriteLine($"Відкинуто рядків:   {rejectedCount}");
            Console.WriteLine($"Поточний стан масиву:{currentCount}/{capacity}");

            if (overflowCount > 0)
            {
                Console.WriteLine("-------------------------------------------------------");
                Console.WriteLine(
                    $"УВАГА (ПЕРЕПОВНЕННЯ): сховище вміщує максимум {capacity} записів. " +
                    $"Завантажено {acceptedCount}, залишилося поза межами: {overflowCount}."
                );
            }

            if (rejectedCount > 0)
            {
                Console.WriteLine("-------------------------------------------------------");
                Console.WriteLine("Деталізація відхилень за типами:");
                Console.WriteLine($"  - Проблеми формату / лапок / порожні рядки: {rejectedBlankOrSyntax}");
                Console.WriteLine($"  - Неправильна кількість полів:               {rejectedWrongColumnCount}");
                Console.WriteLine($"  - Некоректні числа, дати або статуси:       {rejectedInvalidData}");
                Console.WriteLine($"  - Дублікати номера (ID):                   {rejectedDuplicateId}");
                Console.WriteLine("-------------------------------------------------------");
                Console.WriteLine("Перелік відкинутих рядків:");
                for (int i = 0; i < rejectedCount; i++)
                {
                    Console.WriteLine($"  {i + 1}. {rejectedMessages[i]}");
                }
            }

            Console.WriteLine("=======================================================");
        }
    }
}
