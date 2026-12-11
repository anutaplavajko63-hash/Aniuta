using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Lab17_TestingAndHardening
{
    internal static class Program
    {
        // -------------------------------------------------------------------------
        // Константи обмежень сховища та довідників (фіксовані масиви)
        // Для перевірки переповнення (Рівень Б) CAPACITY можна тимчасово змінити на 3
        // -------------------------------------------------------------------------
        private const int CAPACITY = 100;
        private const int MAX_USERS = 30;
        private const int MAX_CATEGORIES = 30;
        private const string DATA_DIR = "data";
        private const string STATE_FILE = "data/state_db.txt";
        private const string CSV_EXPORT_FILE = "data/export_items.csv";
        private const string TEST_LOG_FILE = "data/test_audit.log";
        private const string CSV_SEP = ";";

        private const double MIN_PRICE = 0.01;
        private const double MAX_PRICE = 1000000.00;
        private const int MIN_QTY = 1;
        private const int MAX_QTY = 10000;
        private const double MIN_DISCOUNT = 0.0;
        private const double MAX_DISCOUNT = 90.0;

        // -------------------------------------------------------------------------
        // Паралельні масиви користувачів (Сутність 1: Користувачі)
        // -------------------------------------------------------------------------
        private static int[] userIds = new int[MAX_USERS];
        private static string[] userLogins = new string[MAX_USERS];
        private static string[] userPasswords = new string[MAX_USERS];
        private static string[] userRoles = new string[MAX_USERS];
        private static bool[] userActive = new bool[MAX_USERS];
        private static int userCount = 0;
        private static int nextUserId = 1;
        private static int currentUserIndex = -1;

        // -------------------------------------------------------------------------
        // Паралельні масиви довідника категорій (Сутність 2: Категорії)
        // -------------------------------------------------------------------------
        private static int[] catCodes = new int[MAX_CATEGORIES];
        private static string[] catNames = new string[MAX_CATEGORIES];
        private static string[] catNotes = new string[MAX_CATEGORIES];
        private static bool[] catActive = new bool[MAX_CATEGORIES];
        private static int catCount = 0;
        private static int nextCatCode = 101;

        // -------------------------------------------------------------------------
        // Паралельні масиви основних записів (Сутність 3: Позиції / Записи)
        // -------------------------------------------------------------------------
        private static int[] itemIds = new int[CAPACITY];
        private static string[] itemTitles = new string[CAPACITY];
        private static int[] itemCatCodes = new int[CAPACITY];
        private static double[] itemPrices = new double[CAPACITY];
        private static int[] itemQuantities = new int[CAPACITY];
        private static double[] itemDiscounts = new double[CAPACITY];
        private static DateTime[] itemDates = new DateTime[CAPACITY];
        private static string[] itemStatuses = new string[CAPACITY];
        private static int itemCount = 0;
        private static int nextItemId = 1;

        // -------------------------------------------------------------------------
        // Журнал тестових запусків у пам'яті (фіксований масив для звітності)
        // -------------------------------------------------------------------------
        private const int MAX_AUDIT = 200;
        private static string[] auditSteps = new string[MAX_AUDIT];
        private static string[] auditOutcomes = new string[MAX_AUDIT];
        private static int auditCount = 0;

        // =========================================================================
        // ТОЧКА ВХОДУ ТА ГОЛОВНИЙ ЦИКЛ ПРОГРАМИ
        // =========================================================================
        private static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

            EnsureDataDirectoryExists();
            SeedDefaultAdminIfUsersEmpty();
            RecordAudit("STARTUP", "Ініціалізацію завершено. CAPACITY=" + CAPACITY);

            bool running = true;
            while (running)
            {
                if (currentUserIndex < 0)
                {
                    running = RunAuthMenu();
                }
                else
                {
                    running = RunMainMenu();
                }
            }

            RecordAudit("SHUTDOWN", "Завершення роботи застосунку.");
            WriteAuditFileSafely();
            Console.WriteLine("Роботу завершено. До побачення!");
        }

        private static bool RunAuthMenu()
        {
            Console.WriteLine();
            Console.WriteLine("=== АВТОРИЗАЦІЯ ТА ДОСТУП (КРОК 1) ===");
            Console.WriteLine("1. Вхід у систему");
            Console.WriteLine("2. Реєстрація нового користувача");
            Console.WriteLine("3. Завантажити стан із файлу (перевірка файлу)");
            Console.WriteLine("4. Швидкий перегляд списку логінів (без паролів)");
            Console.WriteLine("0. Вихід із програми");
            Console.Write("Оберіть пункт меню: ");

            string choice = ReadTrimmedLine();
            if (choice == "1")
            {
                HandleLogin();
                return true;
            }
            if (choice == "2")
            {
                HandleRegister();
                return true;
            }
            if (choice == "3")
            {
                HandleLoadStateFromFile();
                return true;
            }
            if (choice == "4")
            {
                PrintRegisteredLogins();
                return true;
            }
            if (choice == "0")
            {
                return false;
            }

            Console.WriteLine("Помилка: невідомий пункт меню '" + choice + "'. Введіть 0..4.");
            RecordAudit("AUTH_MENU", "Некоректний вибір пункту: '" + choice + "'");
            return true;
        }

        private static void SeedDefaultAdminIfUsersEmpty()
        {
            if (userCount > 0)
            {
                return;
            }
            TryAddUserInternal("admin", "Admin123!", "ADMIN", true, out _);
        }

        private static void HandleLogin()
        {
            Console.WriteLine();
            Console.WriteLine("--- Вхід у систему ---");
            if (userCount == 0)
            {
                Console.WriteLine("Помилка: у системі немає жодного зареєстрованого користувача.");
                RecordAudit("LOGIN", "Відмова: порожній список користувачів");
                return;
            }

            string login = ReadNonEmptyInput("Введіть логін: ", "Логін не може бути порожнім.");
            string password = ReadRawPasswordInput("Введіть пароль: ");

            if (string.IsNullOrEmpty(password))
            {
                Console.WriteLine("Відмова у вході: порожній пароль неприпустимий.");
                RecordAudit("LOGIN", "Відмова для логіну '" + login + "': порожній пароль");
                return;
            }

            int idx = FindUserIndexByLoginCaseInsensitive(login);
            if (idx < 0 || idx >= userCount)
            {
                Console.WriteLine("Відмова у вході: користувача з логіном '" + login + "' не знайдено.");
                RecordAudit("LOGIN", "Відмова: неіснуючий логін '" + login + "'");
                return;
            }

            if (!userActive[idx])
            {
                Console.WriteLine("Відмова у вході: обліковий запис '" + userLogins[idx] + "' деактивовано.");
                RecordAudit("LOGIN", "Відмова: неактивний користувач '" + userLogins[idx] + "'");
                return;
            }

            if (userPasswords[idx] != password)
            {
                Console.WriteLine("Відмова у вході: неправильний пароль для логіну '" + userLogins[idx] + "'.");
                RecordAudit("LOGIN", "Відмова: невірний пароль для '" + userLogins[idx] + "'");
                return;
            }

            currentUserIndex = idx;
            Console.WriteLine("Успішний вхід! Вітаємо, " + userLogins[idx] + " (роль: " + userRoles[idx] + ").");
            RecordAudit("LOGIN", "Успішний вхід користувача '" + userLogins[idx] + "' (idx=" + idx + ")");
        }

        private static void HandleRegister()
        {
            Console.WriteLine();
            Console.WriteLine("--- Реєстрація нового користувача ---");
            if (userCount >= MAX_USERS)
            {
                Console.WriteLine("Відмова: досягнуто максимум користувачів (" + MAX_USERS + ").");
                RecordAudit("REGISTER", "Відмова: переповнення масиву користувачів");
                return;
            }

            string login = ReadValidatedLogin("Придумайте логін (3..20 символів, без пробілів): ");
            if (string.IsNullOrEmpty(login))
            {
                Console.WriteLine("Реєстрацію скасовано через некоректний логін.");
                return;
            }

            int existingIdx = FindUserIndexByLoginCaseInsensitive(login);
            if (existingIdx >= 0)
            {
                Console.WriteLine("Відмова: логін '" + login + "' вже зайнятий (збіг без урахування регістру з '" + userLogins[existingIdx] + "').");
                RecordAudit("REGISTER", "Відмова: дублікат логіну '" + login + "'");
                return;
            }

            string password = ReadValidatedPassword("Придумайте пароль (мінімум 4 символи, без пробілів): ");
            if (string.IsNullOrEmpty(password))
            {
                Console.WriteLine("Реєстрацію скасовано через некоректний пароль.");
                return;
            }

            string role = ReadRoleChoice();
            if (TryAddUserInternal(login, password, role, true, out int createdId))
            {
                Console.WriteLine("Користувача зареєстровано успішно! Присвоєно ID=" + createdId + ".");
                RecordAudit("REGISTER", "Створено користувача '" + login + "' (ID=" + createdId + ")");
            }
            else
            {
                Console.WriteLine("Не вдалося зареєструвати користувача.");
            }
        }

        private static bool TryAddUserInternal(string login, string password, string role, bool active, out int assignedId)
        {
            assignedId = -1;
            if (userCount >= MAX_USERS)
            {
                return false;
            }
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            {
                return false;
            }
            if (FindUserIndexByLoginCaseInsensitive(login) >= 0)
            {
                return false;
            }

            int idx = userCount;
            assignedId = nextUserId;
            nextUserId++;

            userIds[idx] = assignedId;
            userLogins[idx] = login;
            userPasswords[idx] = password;
            userRoles[idx] = string.IsNullOrWhiteSpace(role) ? "USER" : role.Trim().ToUpperInvariant();
            userActive[idx] = active;
            userCount++;
            return true;
        }

        private static int FindUserIndexByLoginCaseInsensitive(string login)
        {
            if (string.IsNullOrWhiteSpace(login))
            {
                return -1;
            }
            string target = login.Trim().ToLowerInvariant();
            for (int i = 0; i < userCount; i++)
            {
                if (userLogins[i] != null && userLogins[i].ToLowerInvariant() == target)
                {
                    return i;
                }
            }
            return -1;
        }

        private static void PrintRegisteredLogins()
        {
            Console.WriteLine();
            Console.WriteLine("--- Зареєстровані логіни (кількість: " + userCount + ") ---");
            if (userCount == 0)
            {
                Console.WriteLine("Список користувачів порожній.");
                return;
            }
            for (int i = 0; i < userCount; i++)
            {
                string status = userActive[i] ? "активний" : "вимкнений";
                Console.WriteLine("  [" + (i + 1) + "] ID=" + userIds[i] + " | логін='" + userLogins[i] + "' | роль=" + userRoles[i] + " | " + status);
            }
        }

        // =========================================================================
        // ГОЛОВНЕ МЕНЮ ТА ДОВІДНИК КАТЕГОРІЙ (СУТНІСТЬ 2)
        // =========================================================================
        private static bool RunMainMenu()
        {
            string activeUser = (currentUserIndex >= 0 && currentUserIndex < userCount)
                ? userLogins[currentUserIndex]
                : "unknown";

            Console.WriteLine();
            Console.WriteLine("=== ГОЛОВНЕ МЕНЮ | КОРИСТУВАЧ: " + activeUser + " | ЗАПИСІВ: " + itemCount + "/" + CAPACITY + " ===");
            Console.WriteLine("1. Довідник категорій (перегляд / додавання)");
            Console.WriteLine("2. Додати запис");
            Console.WriteLine("3. Переглянути всі записи");
            Console.WriteLine("4. Пошук записів (назва, категорія, діапазон сум)");
            Console.WriteLine("5. Змінити запис за номером (ID)");
            Console.WriteLine("6. Видалити запис за номером (ID)");
            Console.WriteLine("7. Зведена таблиця та аналітика");
            Console.WriteLine("8. Зберегти стан у файл");
            Console.WriteLine("9. Завантажити стан із файлу");
            Console.WriteLine("10. Експортувати записи у CSV");
            Console.WriteLine("11. Діагностика межових станів та відлагодження (цикл / Locals)");
            Console.WriteLine("12. Вийти з облікового запису (Logout)");
            Console.WriteLine("0. Завершити програму");
            Console.Write("Ваш вибір: ");

            string choice = ReadTrimmedLine();
            switch (choice)
            {
                case "1":
                    RunCategoriesMenu();
                    return true;
                case "2":
                    HandleCreateItem();
                    return true;
                case "3":
                    HandleListAllItems();
                    return true;
                case "4":
                    RunSearchMenu();
                    return true;
                case "5":
                    HandleUpdateItem();
                    return true;
                case "6":
                    HandleDeleteItem();
                    return true;
                case "7":
                    HandleSummaryReport();
                    return true;
                case "8":
                    HandleSaveStateToFile();
                    return true;
                case "9":
                    HandleLoadStateFromFile();
                    return true;
                case "10":
                    HandleExportCsv();
                    return true;
                case "11":
                    RunDiagnosticsMenu();
                    return true;
                case "12":
                    Console.WriteLine("Користувач '" + activeUser + "' вийшов із сеансу.");
                    RecordAudit("LOGOUT", "Вихід користувача '" + activeUser + "'");
                    currentUserIndex = -1;
                    return true;
                case "0":
                    return false;
                default:
                    Console.WriteLine("Помилка: невідомий пункт меню '" + choice + "'. Оберіть значення 0..12.");
                    RecordAudit("MAIN_MENU", "Некоректний пункт '" + choice + "'");
                    return true;
            }
        }

        private static void RunCategoriesMenu()
        {
            bool stay = true;
            while (stay)
            {
                Console.WriteLine();
                Console.WriteLine("--- Довідник категорій (" + catCount + "/" + MAX_CATEGORIES + ") ---");
                Console.WriteLine("1. Показати всі категорії");
                Console.WriteLine("2. Додати нову категорію");
                Console.WriteLine("3. Змінити статус активності категорії");
                Console.WriteLine("0. Повернутися до головного меню");
                Console.Write("Оберіть дію: ");

                string cmd = ReadTrimmedLine();
                if (cmd == "1")
                {
                    PrintAllCategories();
                }
                else if (cmd == "2")
                {
                    HandleAddCategory();
                }
                else if (cmd == "3")
                {
                    HandleToggleCategoryActive();
                }
                else if (cmd == "0")
                {
                    stay = false;
                }
                else
                {
                    Console.WriteLine("Некоректна команда довідника: '" + cmd + "'.");
                }
            }
        }

        private static void PrintAllCategories()
        {
            Console.WriteLine();
            if (catCount == 0)
            {
                Console.WriteLine("Довідник категорій порожній. Спочатку додайте хоча б одну категорію.");
                return;
            }

            Console.WriteLine("Код    | Назва                          | Статус     | Примітка");
            Console.WriteLine("-------+--------------------------------+------------+-------------------------");
            for (int i = 0; i < catCount; i++)
            {
                string st = catActive[i] ? "АКТИВНА" : "АРХІВ";
                string n = PadOrTrim(catNames[i], 30);
                string note = PadOrTrim(catNotes[i], 25);
                Console.WriteLine(catCodes[i].ToString().PadRight(7) + "| " + n + " | " + st.PadRight(10) + " | " + note);
            }
        }

        private static void HandleAddCategory()
        {
            if (catCount >= MAX_CATEGORIES)
            {
                Console.WriteLine("Відмова: довідник категорій заповнений (" + MAX_CATEGORIES + ").");
                RecordAudit("CAT_ADD", "Відмова: переповнення довідника");
                return;
            }

            string name = ReadNonEmptyInput("Введіть назву категорії: ", "Назва категорії не може бути порожньою або складатися лише з пробілів.");
            int dupIdx = FindCategoryIndexByNameCaseInsensitive(name);
            if (dupIdx >= 0)
            {
                Console.WriteLine("Відмова: категорія з такою назвою вже існує (код " + catCodes[dupIdx] + ").");
                RecordAudit("CAT_ADD", "Відмова: дублікат назви '" + name + "'");
                return;
            }

            Console.Write("Введіть примітку (можна залишити порожнім): ");
            string note = ReadTrimmedLine();
            if (string.IsNullOrEmpty(note))
            {
                note = "-";
            }

            int code = nextCatCode;
            nextCatCode++;
            int idx = catCount;
            catCodes[idx] = code;
            catNames[idx] = name;
            catNotes[idx] = note;
            catActive[idx] = true;
            catCount++;

            Console.WriteLine("Категорію додано! Код: " + code + ", назва: '" + name + "'.");
            RecordAudit("CAT_ADD", "Додано категорію код=" + code + " '" + name + "'");
        }

        private static void HandleToggleCategoryActive()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник категорій порожній.");
                return;
            }
            PrintAllCategories();
            int code = ReadIntInRange("Введіть код категорії для зміни статусу: ", 1, 999999);
            int idx = FindCategoryIndexByCode(code);
            if (idx < 0)
            {
                Console.WriteLine("Категорію з кодом " + code + " не знайдено.");
                return;
            }
            catActive[idx] = !catActive[idx];
            string newState = catActive[idx] ? "АКТИВНА" : "АРХІВ";
            Console.WriteLine("Статус категорії " + code + " ('" + catNames[idx] + "') змінено на: " + newState);
            RecordAudit("CAT_TOGGLE", "Код=" + code + " -> " + newState);
        }

        private static int FindCategoryIndexByCode(int code)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catCodes[i] == code)
                {
                    return i;
                }
            }
            return -1;
        }

        private static int FindCategoryIndexByNameCaseInsensitive(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return -1;
            }
            string target = name.Trim().ToLowerInvariant();
            for (int i = 0; i < catCount; i++)
            {
                if (catNames[i] != null && catNames[i].ToLowerInvariant() == target)
                {
                    return i;
                }
            }
            return -1;
        }

        // =========================================================================
        // CRUD-ОПЕРАЦІЇ НАД ОСНОВНИМИ ЗАПИСАМИ (СУТНІСТЬ 3)
        // =========================================================================
        private static void HandleCreateItem()
        {
            Console.WriteLine();
            Console.WriteLine("--- Додавання нового запису ---");

            // Критична межова перевірка: повне сховище (CAPACITY)
            if (itemCount >= CAPACITY)
            {
                Console.WriteLine("Відмова: сховище заповнене (" + itemCount + "/" + CAPACITY + "). Спочатку видаліть запис або збільште CAPACITY.");
                RecordAudit("ITEM_ADD", "Відмова: переповнення сховища CAPACITY=" + CAPACITY);
                return;
            }

            if (catCount == 0)
            {
                Console.WriteLine("Відмова: довідник категорій порожній. Спочатку створіть категорію у пункті 1.");
                RecordAudit("ITEM_ADD", "Відмова: немає категорій");
                return;
            }

            string title = ReadNonEmptyInput("Введіть назву запису: ", "Назва запису не може бути порожньою або з самих пробілів.");

            PrintAllCategories();
            int catCode = ReadIntInRange("Введіть код категорії: ", 1, 999999);
            int catIdx = FindCategoryIndexByCode(catCode);
            if (catIdx < 0)
            {
                Console.WriteLine("Відмова: категорії з кодом " + catCode + " не існує.");
                RecordAudit("ITEM_ADD", "Відмова: неіснуючий код категорії " + catCode);
                return;
            }
            if (!catActive[catIdx])
            {
                Console.WriteLine("Відмова: категорія '" + catNames[catIdx] + "' перебуває в архіві.");
                RecordAudit("ITEM_ADD", "Відмова: неактивна категорія код=" + catCode);
                return;
            }

            double price = ReadDoubleInRange("Введіть ціну (" + MIN_PRICE + ".." + MAX_PRICE + "): ", MIN_PRICE, MAX_PRICE);
            int qty = ReadIntInRange("Введіть кількість (" + MIN_QTY + ".." + MAX_QTY + "): ", MIN_QTY, MAX_QTY);
            double discount = ReadDoubleInRange("Введіть знижку % (" + MIN_DISCOUNT + ".." + MAX_DISCOUNT + "): ", MIN_DISCOUNT, MAX_DISCOUNT);
            DateTime dt = ReadDateNotInFuture("Введіть дату операції (РРРР-ММ-ДД або ДД.ММ.РРРР, не в майбутньому): ");
            string status = ReadStatusChoice("НОВИЙ");

            int id = nextItemId;
            nextItemId++;
            int idx = itemCount;

            itemIds[idx] = id;
            itemTitles[idx] = title;
            itemCatCodes[idx] = catCode;
            itemPrices[idx] = price;
            itemQuantities[idx] = qty;
            itemDiscounts[idx] = discount;
            itemDates[idx] = dt;
            itemStatuses[idx] = status;
            itemCount++;

            double lineTotal = ComputeLineTotal(price, qty, discount);
            Console.WriteLine("Запис додано! Номер (ID)=" + id + ", позиція в масиві=" + idx + ", сума=" + lineTotal.ToString("F2"));
            RecordAudit("ITEM_ADD", "Додано ID=" + id + " '" + title + "' сума=" + lineTotal.ToString("F2"));
        }

        private static void HandleListAllItems()
        {
            Console.WriteLine();
            if (itemCount == 0)
            {
                Console.WriteLine("Сховище порожнє: записів немає.");
                RecordAudit("ITEM_LIST", "Порожнє сховище");
                return;
            }

            PrintItemsTableHeader();
            for (int i = 0; i < itemCount; i++)
            {
                PrintSingleItemRow(i);
            }
            Console.WriteLine("Усього записів: " + itemCount + " з " + CAPACITY + ".");
            RecordAudit("ITEM_LIST", "Виведено записів: " + itemCount);
        }

        private static void RunSearchMenu()
        {
            if (itemCount == 0)
            {
                Console.WriteLine("Пошук неможливий: сховище порожнє (записів немає).");
                RecordAudit("SEARCH", "Відмова: порожнє сховище");
                return;
            }

            Console.WriteLine();
            Console.WriteLine("--- Пошук записів ---");
            Console.WriteLine("1. За фрагментом назви (без урахування регістру)");
            Console.WriteLine("2. За кодом категорії");
            Console.WriteLine("3. За діапазоном підсумкової суми [мін; макс]");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть режим пошуку: ");

            string mode = ReadTrimmedLine();
            if (mode == "1")
            {
                SearchByTitleSubstring();
            }
            else if (mode == "2")
            {
                SearchByCategoryCode();
            }
            else if (mode == "3")
            {
                SearchByAmountRange();
            }
            else if (mode == "0")
            {
                return;
            }
            else
            {
                Console.WriteLine("Некоректний режим пошуку: '" + mode + "'.");
            }
        }

        private static void SearchByTitleSubstring()
        {
            Console.Write("Введіть підрядок для пошуку в назві: ");
            string query = ReadTrimmedLine();
            if (string.IsNullOrEmpty(query))
            {
                Console.WriteLine("Помилка пошуку: порожній запит не виконується. Введіть хоча б 1 символ.");
                RecordAudit("SEARCH_TITLE", "Відмова: порожній запит");
                return;
            }

            string qLower = query.ToLowerInvariant();
            int matches = 0;
            PrintItemsTableHeader();
            for (int i = 0; i < itemCount; i++)
            {
                string t = itemTitles[i] ?? string.Empty;
                if (t.ToLowerInvariant().Contains(qLower))
                {
                    PrintSingleItemRow(i);
                    matches++;
                }
            }

            if (matches == 0)
            {
                Console.WriteLine("За запитом '" + query + "' збігів не знайдено.");
            }
            else
            {
                Console.WriteLine("Знайдено збігів: " + matches + ".");
            }
            RecordAudit("SEARCH_TITLE", "Запит='" + query + "', збігів=" + matches);
        }

        private static void SearchByCategoryCode()
        {
            int code = ReadIntInRange("Введіть код категорії для пошуку: ", 1, 999999);
            int matches = 0;
            PrintItemsTableHeader();
            for (int i = 0; i < itemCount; i++)
            {
                if (itemCatCodes[i] == code)
                {
                    PrintSingleItemRow(i);
                    matches++;
                }
            }
            if (matches == 0)
            {
                Console.WriteLine("Записів із кодом категорії " + code + " не знайдено.");
            }
            else
            {
                Console.WriteLine("Знайдено записів за категорією " + code + ": " + matches + ".");
            }
            RecordAudit("SEARCH_CAT", "Код=" + code + ", збігів=" + matches);
        }

        private static void SearchByAmountRange()
        {
            double minVal = ReadDoubleInRange("Введіть нижню межу суми (>= 0): ", 0.0, 100000000.0);
            double maxVal = ReadDoubleInRange("Введіть верхню межу суми (>= 0): ", 0.0, 100000000.0);

            // Перевірка межового випадку: нижня межа більша за верхню
            if (minVal > maxVal)
            {
                Console.WriteLine("Помилка діапазону: нижня межа (" + minVal.ToString("F2") + ") більша за верхню (" + maxVal.ToString("F2") + ").");
                RecordAudit("SEARCH_RANGE", "Відмова: min=" + minVal + " > max=" + maxVal);
                return;
            }

            int matches = 0;
            PrintItemsTableHeader();
            for (int i = 0; i < itemCount; i++)
            {
                double total = ComputeLineTotal(itemPrices[i], itemQuantities[i], itemDiscounts[i]);
                if (total >= minVal && total <= maxVal)
                {
                    PrintSingleItemRow(i);
                    matches++;
                }
            }
            Console.WriteLine("Знайдено записів у діапазоні [" + minVal.ToString("F2") + "; " + maxVal.ToString("F2") + "]: " + matches + ".");
            RecordAudit("SEARCH_RANGE", "[" + minVal + ";" + maxVal + "], збігів=" + matches);
        }

        private static void HandleUpdateItem()
        {
            Console.WriteLine();
            Console.WriteLine("--- Зміна запису (порожній Enter зберігає поточне значення) ---");
            if (itemCount == 0)
            {
                Console.WriteLine("Зміна неможлива: сховище порожнє.");
                return;
            }

            int targetId = ReadIntInRange("Введіть номер (ID) запису для зміни: ", 1, 999999999);
            int idx = FindItemIndexById(targetId);
            if (idx < 0)
            {
                Console.WriteLine("Відмова: запису з номером (ID)=" + targetId + " не знайдено.");
                RecordAudit("ITEM_UPD", "Відмова: неіснуючий ID=" + targetId);
                return;
            }

            Console.WriteLine("Поточний запис: ID=" + itemIds[idx] + " (номер запису фіксований і не змінюється).");

            // Назва: Enter залишає поточну
            Console.Write("Нова назва [" + itemTitles[idx] + "]: ");
            string newTitle = ReadTrimmedLine();
            if (!string.IsNullOrEmpty(newTitle))
            {
                itemTitles[idx] = newTitle;
            }

            // Код категорії: Enter залишає поточний
            Console.Write("Новий код категорії [" + itemCatCodes[idx] + "]: ");
            string catInput = ReadTrimmedLine();
            if (!string.IsNullOrEmpty(catInput))
            {
                if (int.TryParse(catInput, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedCat) && FindCategoryIndexByCode(parsedCat) >= 0)
                {
                    itemCatCodes[idx] = parsedCat;
                }
                else
                {
                    Console.WriteLine("Попередження: некоректний або неіснуючий код категорії '" + catInput + "' — залишено попереднє значення " + itemCatCodes[idx] + ".");
                }
            }

            // Ціна: Enter залишає поточну
            Console.Write("Нова ціна [" + itemPrices[idx].ToString("F2") + "]: ");
            string priceInput = ReadTrimmedLine();
            if (!string.IsNullOrEmpty(priceInput))
            {
                if (TryParseDoubleFlexible(priceInput, out double parsedPrice) && parsedPrice >= MIN_PRICE && parsedPrice <= MAX_PRICE)
                {
                    itemPrices[idx] = parsedPrice;
                }
                else
                {
                    Console.WriteLine("Попередження: ціна '" + priceInput + "' поза межами або не число — залишено попереднє значення.");
                }
            }

            // Кількість: Enter залишає поточну
            Console.Write("Нова кількість [" + itemQuantities[idx] + "]: ");
            string qtyInput = ReadTrimmedLine();
            if (!string.IsNullOrEmpty(qtyInput))
            {
                if (int.TryParse(qtyInput, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsedQty) && parsedQty >= MIN_QTY && parsedQty <= MAX_QTY)
                {
                    itemQuantities[idx] = parsedQty;
                }
                else
                {
                    Console.WriteLine("Попередження: кількість '" + qtyInput + "' поза межами або не ціле число — залишено попереднє значення.");
                }
            }

            // Знижка: Enter залишає поточну
            Console.Write("Нова знижка % [" + itemDiscounts[idx].ToString("F2") + "]: ");
            string discInput = ReadTrimmedLine();
            if (!string.IsNullOrEmpty(discInput))
            {
                if (TryParseDoubleFlexible(discInput, out double parsedDisc) && parsedDisc >= MIN_DISCOUNT && parsedDisc <= MAX_DISCOUNT)
                {
                    itemDiscounts[idx] = parsedDisc;
                }
                else
                {
                    Console.WriteLine("Попередження: знижка '" + discInput + "' поза межами — залишено попереднє значення.");
                }
            }

            // Дата: Enter залишає поточну
            Console.Write("Нова дата [" + itemDates[idx].ToString("yyyy-MM-dd") + "]: ");
            string dateInput = ReadTrimmedLine();
            if (!string.IsNullOrEmpty(dateInput))
            {
                if (TryParseUserDate(dateInput, out DateTime parsedDate) && parsedDate.Date <= DateTime.Today)
                {
                    itemDates[idx] = parsedDate.Date;
                }
                else
                {
                    Console.WriteLine("Попередження: дата '" + dateInput + "' некоректна або в майбутньому — залишено попереднє значення.");
                }
            }

            // Статус: Enter залишає поточний
            Console.Write("Новий статус (НОВИЙ / ПІДТВЕРДЖЕНО / ВИКОНАНО / СКАСОВАНО) [" + itemStatuses[idx] + "]: ");
            string statusInput = ReadTrimmedLine().ToUpperInvariant();
            if (!string.IsNullOrEmpty(statusInput))
            {
                if (IsValidStatus(statusInput))
                {
                    itemStatuses[idx] = statusInput;
                }
                else
                {
                    Console.WriteLine("Попередження: невідомий статус '" + statusInput + "' — залишено попереднє значення.");
                }
            }

            Console.WriteLine("Оновлення завершено для запису ID=" + itemIds[idx] + ".");
            RecordAudit("ITEM_UPD", "Оновлено ID=" + itemIds[idx]);
        }

        private static void HandleDeleteItem()
        {
            Console.WriteLine();
            Console.WriteLine("--- Видалення запису ---");
            if (itemCount == 0)
            {
                Console.WriteLine("Видалення неможливе: сховище порожнє.");
                RecordAudit("ITEM_DEL", "Відмова: порожнє сховище");
                return;
            }

            int targetId = ReadIntInRange("Введіть номер (ID) запису для видалення: ", 1, 999999999);
            int idx = FindItemIndexById(targetId);
            if (idx < 0)
            {
                Console.WriteLine("Відмова: запису з номером (ID)=" + targetId + " не знайдено. Сховище без змін.");
                RecordAudit("ITEM_DEL", "Відмова: неіснуючий ID=" + targetId);
                return;
            }

            Console.WriteLine("Видаляється запис ID=" + itemIds[idx] + " | назва='" + itemTitles[idx] + "' | позиція=" + idx + " із " + itemCount + ".");
            Console.Write("Підтвердіть видалення (введіть ТАК для підтвердження): ");
            string confirm = ReadTrimmedLine().ToUpperInvariant();
            if (confirm != "ТАК" && confirm != "YES" && confirm != "Y")
            {
                Console.WriteLine("Видалення скасовано користувачем. Дані збережено без змін.");
                RecordAudit("ITEM_DEL", "Скасовано користувачем для ID=" + targetId);
                return;
            }

            // Зсув усіх паралельних масивів вліво на 1 позицію від idx до itemCount - 2
            // та очищення останнього зайнятого елемента (itemCount - 1)
            for (int i = idx; i < itemCount - 1; i++)
            {
                itemIds[i] = itemIds[i + 1];
                itemTitles[i] = itemTitles[i + 1];
                itemCatCodes[i] = itemCatCodes[i + 1];
                itemPrices[i] = itemPrices[i + 1];
                itemQuantities[i] = itemQuantities[i + 1];
                itemDiscounts[i] = itemDiscounts[i + 1];
                itemDates[i] = itemDates[i + 1];
                itemStatuses[i] = itemStatuses[i + 1];
            }

            int lastIdx = itemCount - 1;
            itemIds[lastIdx] = 0;
            itemTitles[lastIdx] = null;
            itemCatCodes[lastIdx] = 0;
            itemPrices[lastIdx] = 0.0;
            itemQuantities[lastIdx] = 0;
            itemDiscounts[lastIdx] = 0.0;
            itemDates[lastIdx] = DateTime.MinValue;
            itemStatuses[lastIdx] = null;
            itemCount--;

            Console.WriteLine("Запис ID=" + targetId + " успішно видалено. Залишилось записів: " + itemCount + ".");
            RecordAudit("ITEM_DEL", "Видалено ID=" + targetId + ", залишилось=" + itemCount);
        }

        private static int FindItemIndexById(int id)
        {
            for (int i = 0; i < itemCount; i++)
            {
                if (itemIds[i] == id)
                {
                    return i;
                }
            }
            return -1;
        }

        // =========================================================================
        // ЗВЕДЕНА ТАБЛИЦЯ ТА АНАЛІТИКА (ЗАХИСТ ВІД NaN ТА ДІЛЕННЯ НА НУЛЬ)
        // =========================================================================
        private static void HandleSummaryReport()
        {
            Console.WriteLine();
            Console.WriteLine("=== ЗВЕДЕНА ТАБЛИЦЯ ТА АНАЛІТИКА ===");

            if (itemCount == 0)
            {
                Console.WriteLine("Підсумки не сформовано: записів немає (сховище порожнє).");
                Console.WriteLine("Загальна сума: 0.00 | Середня сума: 0.00 | Мін: 0.00 | Макс: 0.00");
                RecordAudit("SUMMARY", "Порожнє сховище: виведено повідомлення про відсутність записів");
                return;
            }

            double grandTotal = 0.0;
            int totalQty = 0;
            double minAmount = double.MaxValue;
            double maxAmount = double.MinValue;

            // Суворо i < itemCount (ніколи <= itemCount, щоб не зачепити незаповнені комірки)
            for (int i = 0; i < itemCount; i++)
            {
                double lineAmt = ComputeLineTotal(itemPrices[i], itemQuantities[i], itemDiscounts[i]);
                grandTotal += lineAmt;
                totalQty += itemQuantities[i];
                if (lineAmt < minAmount) minAmount = lineAmt;
                if (lineAmt > maxAmount) maxAmount = lineAmt;
            }

            // Безпечне ділення: itemCount тут гарантовано > 0
            double avgAmount = grandTotal / itemCount;

            Console.WriteLine("Кількість записів:   " + itemCount);
            Console.WriteLine("Сумарна кількість:   " + totalQty);
            Console.WriteLine("Загальна сума:       " + grandTotal.ToString("F2"));
            Console.WriteLine("Середня сума запису: " + avgAmount.ToString("F2"));
            Console.WriteLine("Мінімальна сума:    " + minAmount.ToString("F2"));
            Console.WriteLine("Максимальна сума:   " + maxAmount.ToString("F2"));

            Console.WriteLine();
            Console.WriteLine("--- Зведена таблиця за категоріями ---");
            Console.WriteLine("Код    | Категорія                      | К-сть записів | Сума");
            Console.WriteLine("-------+--------------------------------+---------------+-----------");

            for (int c = 0; c < catCount; c++)
            {
                int cCode = catCodes[c];
                int cItems = 0;
                double cSum = 0.0;
                for (int i = 0; i < itemCount; i++)
                {
                    if (itemCatCodes[i] == cCode)
                    {
                        cItems++;
                        cSum += ComputeLineTotal(itemPrices[i], itemQuantities[i], itemDiscounts[i]);
                    }
                }
                string cName = PadOrTrim(catNames[c], 30);
                Console.WriteLine(cCode.ToString().PadRight(7) + "| " + cName + " | " + cItems.ToString().PadRight(13) + " | " + cSum.ToString("F2").PadLeft(9));
            }

            Console.WriteLine();
            Console.WriteLine("--- Зведена таблиця за статусами ---");
            string[] knownStatuses = new string[] { "НОВИЙ", "ПІДТВЕРДЖЕНО", "ВИКОНАНО", "СКАСОВАНО" };
            for (int s = 0; s < knownStatuses.Length; s++)
            {
                string stName = knownStatuses[s];
                int stCount = 0;
                double stSum = 0.0;
                for (int i = 0; i < itemCount; i++)
                {
                    if (itemStatuses[i] == stName)
                    {
                        stCount++;
                        stSum += ComputeLineTotal(itemPrices[i], itemQuantities[i], itemDiscounts[i]);
                    }
                }
                Console.WriteLine("  " + stName.PadRight(14) + ": записів=" + stCount + ", сума=" + stSum.ToString("F2"));
            }

            RecordAudit("SUMMARY", "Сформовано зведену таблицю. Записів=" + itemCount + ", сума=" + grandTotal.ToString("F2"));
        }

        // =========================================================================
        // ЗБЕРЕЖЕННЯ, ЗАВАНТАЖЕННЯ ТА ЕКСПОРТ У CSV
        // =========================================================================
        private static void HandleSaveStateToFile()
        {
            EnsureDataDirectoryExists();
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("META|" + nextUserId + "|" + nextCatCode + "|" + nextItemId);
                sb.AppendLine("USERS|" + userCount);
                for (int i = 0; i < userCount; i++)
                {
                    sb.AppendLine(EscapePipe(userIds[i].ToString()) + "|" +
                                  EscapePipe(userLogins[i]) + "|" +
                                  EscapePipe(userPasswords[i]) + "|" +
                                  EscapePipe(userRoles[i]) + "|" +
                                  (userActive[i] ? "1" : "0"));
                }

                sb.AppendLine("CATS|" + catCount);
                for (int i = 0; i < catCount; i++)
                {
                    sb.AppendLine(EscapePipe(catCodes[i].ToString()) + "|" +
                                  EscapePipe(catNames[i]) + "|" +
                                  EscapePipe(catNotes[i]) + "|" +
                                  (catActive[i] ? "1" : "0"));
                }

                sb.AppendLine("ITEMS|" + itemCount);
                for (int i = 0; i < itemCount; i++)
                {
                    sb.AppendLine(EscapePipe(itemIds[i].ToString()) + "|" +
                                  EscapePipe(itemTitles[i]) + "|" +
                                  EscapePipe(itemCatCodes[i].ToString()) + "|" +
                                  itemPrices[i].ToString("F4", CultureInfo.InvariantCulture) + "|" +
                                  itemQuantities[i].ToString(CultureInfo.InvariantCulture) + "|" +
                                  itemDiscounts[i].ToString("F4", CultureInfo.InvariantCulture) + "|" +
                                  itemDates[i].ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "|" +
                                  EscapePipe(itemStatuses[i]));
                }

                File.WriteAllText(STATE_FILE, sb.ToString(), new UTF8Encoding(false));
                Console.WriteLine("Стан успішно збережено у файл '" + STATE_FILE + "' (записів: " + itemCount + ").");
                RecordAudit("SAVE_FILE", "Збережено у '" + STATE_FILE + "', записів=" + itemCount);
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine("Помилка доступу під час запису у файл (можливо, файл відкрито в іншій програмі): " + ex.Message);
                RecordAudit("SAVE_FILE", "Помилка доступу: " + ex.Message);
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка вводу-виводу під час збереження файлу: " + ex.Message);
                RecordAudit("SAVE_FILE", "IOException: " + ex.Message);
            }
        }

        private static void HandleLoadStateFromFile()
        {
            Console.WriteLine();
            Console.WriteLine("--- Завантаження стану з файлу '" + STATE_FILE + "' ---");

            if (!File.Exists(STATE_FILE))
            {
                Console.WriteLine("Повідомлення: файл даних '" + STATE_FILE + "' не знайдено. Залишено поточний стан у пам'яті.");
                RecordAudit("LOAD_FILE", "Файл відсутній: '" + STATE_FILE + "'");
                return;
            }

            string[] allLines;
            try
            {
                allLines = File.ReadAllLines(STATE_FILE, Encoding.UTF8);
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка читання файлу (можливо, відкритий в Excel): " + ex.Message);
                RecordAudit("LOAD_FILE", "IOException при читанні: " + ex.Message);
                return;
            }

            if (allLines == null || allLines.Length == 0)
            {
                Console.WriteLine("Помилка: файл '" + STATE_FILE + "' порожній (0 рядків). Поточний стан збережено без змін.");
                RecordAudit("LOAD_FILE", "Порожній файл (0 рядків)");
                return;
            }

            // Тимчасові буферні масиви: якщо файл містить більше записів ніж CAPACITY,
            // не ламаємо поточний стан, а попереджаємо або завантажуємо в межах CAPACITY
            int[] bufItemIds = new int[CAPACITY];
            string[] bufItemTitles = new string[CAPACITY];
            int[] bufItemCatCodes = new int[CAPACITY];
            double[] bufItemPrices = new double[CAPACITY];
            int[] bufItemQuantities = new int[CAPACITY];
            double[] bufItemDiscounts = new double[CAPACITY];
            DateTime[] bufItemDates = new DateTime[CAPACITY];
            string[] bufItemStatuses = new string[CAPACITY];
            int bufItemCount = 0;

            int[] bufUserIds = new int[MAX_USERS];
            string[] bufUserLogins = new string[MAX_USERS];
            string[] bufUserPasswords = new string[MAX_USERS];
            string[] bufUserRoles = new string[MAX_USERS];
            bool[] bufUserActive = new bool[MAX_USERS];
            int bufUserCount = 0;

            int[] bufCatCodes = new int[MAX_CATEGORIES];
            string[] bufCatNames = new string[MAX_CATEGORIES];
            string[] bufCatNotes = new string[MAX_CATEGORIES];
            bool[] bufCatActive = new bool[MAX_CATEGORIES];
            int bufCatCount = 0;

            int loadedNextUserId = 1;
            int loadedNextCatCode = 101;
            int loadedNextItemId = 1;
            string section = "";
            int skippedMalformedLines = 0;
            int overflowItemLines = 0;

            for (int lineIdx = 0; lineIdx < allLines.Length; lineIdx++)
            {
                string raw = allLines[lineIdx];
                if (string.IsNullOrWhiteSpace(raw))
                {
                    continue;
                }

                string[] parts = SplitByUnescapedPipe(raw);
                if (parts.Length > 0 && parts[0] == "META")
                {
                    section = "META";
                    if (parts.Length >= 4)
                    {
                        int.TryParse(parts[1], out loadedNextUserId);
                        int.TryParse(parts[2], out loadedNextCatCode);
                        int.TryParse(parts[3], out loadedNextItemId);
                    }
                    continue;
                }
                if (parts.Length > 0 && parts[0] == "USERS")
                {
                    section = "USERS";
                    continue;
                }
                if (parts.Length > 0 && parts[0] == "CATS")
                {
                    section = "CATS";
                    continue;
                }
                if (parts.Length > 0 && parts[0] == "ITEMS")
                {
                    section = "ITEMS";
                    continue;
                }

                if (section == "USERS")
                {
                    if (parts.Length < 5 || bufUserCount >= MAX_USERS)
                    {
                        skippedMalformedLines++;
                        continue;
                    }
                    if (int.TryParse(parts[0], out int uId) && !string.IsNullOrWhiteSpace(parts[1]) && !string.IsNullOrEmpty(parts[2]))
                    {
                        bufUserIds[bufUserCount] = uId;
                        bufUserLogins[bufUserCount] = UnescapePipe(parts[1]);
                        bufUserPasswords[bufUserCount] = UnescapePipe(parts[2]);
                        bufUserRoles[bufUserCount] = UnescapePipe(parts[3]);
                        bufUserActive[bufUserCount] = (parts[4].Trim() == "1");
                        bufUserCount++;
                    }
                    else
                    {
                        skippedMalformedLines++;
                    }
                }
                else if (section == "CATS")
                {
                    if (parts.Length < 4 || bufCatCount >= MAX_CATEGORIES)
                    {
                        skippedMalformedLines++;
                        continue;
                    }
                    if (int.TryParse(parts[0], out int cCode) && !string.IsNullOrWhiteSpace(parts[1]))
                    {
                        bufCatCodes[bufCatCount] = cCode;
                        bufCatNames[bufCatCount] = UnescapePipe(parts[1]);
                        bufCatNotes[bufCatCount] = UnescapePipe(parts[2]);
                        bufCatActive[bufCatCount] = (parts[3].Trim() == "1");
                        bufCatCount++;
                    }
                    else
                    {
                        skippedMalformedLines++;
                    }
                }
                else if (section == "ITEMS")
                {
                    // Рядок із неповним набором полів має < 8 колонок -> пропускаємо безпечно
                    if (parts.Length < 8)
                    {
                        skippedMalformedLines++;
                        Console.WriteLine("Увага: рядок #" + (lineIdx + 1) + " має неповний набір полів (" + parts.Length + "/8) — пропущено.");
                        continue;
                    }

                    if (bufItemCount >= CAPACITY)
                    {
                        overflowItemLines++;
                        continue;
                    }

                    bool okId = int.TryParse(parts[0], out int iId);
                    string iTitle = UnescapePipe(parts[1]);
                    bool okCat = int.TryParse(parts[2], out int iCat);
                    bool okPrice = TryParseDoubleStrict(parts[3], out double iPrice);
                    bool okQty = int.TryParse(parts[4], out int iQty);
                    bool okDisc = TryParseDoubleStrict(parts[5], out double iDisc);
                    bool okDate = TryParseUserDate(parts[6], out DateTime iDate);
                    string iStatus = UnescapePipe(parts[7]).ToUpperInvariant();

                    if (okId && !string.IsNullOrWhiteSpace(iTitle) && okCat && okPrice && okQty && okDisc && okDate && IsValidStatus(iStatus))
                    {
                        bufItemIds[bufItemCount] = iId;
                        bufItemTitles[bufItemCount] = iTitle;
                        bufItemCatCodes[bufItemCount] = iCat;
                        bufItemPrices[bufItemCount] = iPrice;
                        bufItemQuantities[bufItemCount] = iQty;
                        bufItemDiscounts[bufItemCount] = iDisc;
                        bufItemDates[bufItemCount] = iDate.Date;
                        bufItemStatuses[bufItemCount] = iStatus;
                        bufItemCount++;
                    }
                    else
                    {
                        skippedMalformedLines++;
                        Console.WriteLine("Увага: рядок #" + (lineIdx + 1) + " містить некоректні значення — пропущено.");
                    }
                }
            }

            if (overflowItemLines > 0)
            {
                Console.WriteLine("Попередження переповнення: у файлі знайдено зайвих записів понад CAPACITY (" + CAPACITY + "): " + overflowItemLines + ". Завантажено перші " + bufItemCount + ".");
            }

            // Копіюємо буфери у робочі масиви (якщо користувачі/категорії у файлі є)
            if (bufUserCount > 0)
            {
                ClearUsersArrays();
                for (int i = 0; i < bufUserCount; i++)
                {
                    userIds[i] = bufUserIds[i];
                    userLogins[i] = bufUserLogins[i];
                    userPasswords[i] = bufUserPasswords[i];
                    userRoles[i] = bufUserRoles[i];
                    userActive[i] = bufUserActive[i];
                }
                userCount = bufUserCount;
                currentUserIndex = -1;
            }

            if (bufCatCount > 0)
            {
                ClearCategoriesArrays();
                for (int i = 0; i < bufCatCount; i++)
                {
                    catCodes[i] = bufCatCodes[i];
                    catNames[i] = bufCatNames[i];
                    catNotes[i] = bufCatNotes[i];
                    catActive[i] = bufCatActive[i];
                }
                catCount = bufCatCount;
            }

            ClearItemsArrays();
            for (int i = 0; i < bufItemCount; i++)
            {
                itemIds[i] = bufItemIds[i];
                itemTitles[i] = bufItemTitles[i];
                itemCatCodes[i] = bufItemCatCodes[i];
                itemPrices[i] = bufItemPrices[i];
                itemQuantities[i] = bufItemQuantities[i];
                itemDiscounts[i] = bufItemDiscounts[i];
                itemDates[i] = bufItemDates[i];
                itemStatuses[i] = bufItemStatuses[i];
            }
            itemCount = bufItemCount;

            nextUserId = Math.Max(loadedNextUserId, ComputeMaxId(userIds, userCount) + 1);
            nextCatCode = Math.Max(loadedNextCatCode, ComputeMaxId(catCodes, catCount) + 101);
            nextItemId = Math.Max(loadedNextItemId, ComputeMaxId(itemIds, itemCount) + 1);

            Console.WriteLine("Завантаження завершено! Записів: " + itemCount + "/" + CAPACITY + ", категорій: " + catCount + ", пропущено рядків: " + skippedMalformedLines + ".");
            RecordAudit("LOAD_FILE", "Завантажено записів=" + itemCount + ", пропущено=" + skippedMalformedLines + ", overflow=" + overflowItemLines);
        }

        private static void HandleExportCsv()
        {
            Console.WriteLine();
            Console.WriteLine("--- Експорт записів у CSV ('" + CSV_EXPORT_FILE + "') ---");
            if (itemCount == 0)
            {
                Console.WriteLine("Експорт скасовано: немає записів для вивантаження.");
                RecordAudit("EXPORT_CSV", "Відмова: порожнє сховище");
                return;
            }

            EnsureDataDirectoryExists();
            try
            {
                // Використовуємо роздільник ';' та UTF-8 з BOM для коректного відкриття в Excel
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(string.Join(CSV_SEP, new string[]
                {
                    "Id", "Title", "CategoryCode", "CategoryName", "Price", "Quantity", "DiscountPercent", "LineTotal", "Date", "Status"
                }));

                for (int i = 0; i < itemCount; i++)
                {
                    int cIdx = FindCategoryIndexByCode(itemCatCodes[i]);
                    string cName = (cIdx >= 0) ? catNames[cIdx] : "UNKNOWN";
                    double lineTotal = ComputeLineTotal(itemPrices[i], itemQuantities[i], itemDiscounts[i]);

                    // Числа форматуємо через invariant крапку, щоб ';' не розбивав поля в Excel/CSV
                    string[] row = new string[]
                    {
                        EscapeCsvCell(itemIds[i].ToString(CultureInfo.InvariantCulture)),
                        EscapeCsvCell(itemTitles[i]),
                        EscapeCsvCell(itemCatCodes[i].ToString(CultureInfo.InvariantCulture)),
                        EscapeCsvCell(cName),
                        EscapeCsvCell(itemPrices[i].ToString("F2", CultureInfo.InvariantCulture)),
                        EscapeCsvCell(itemQuantities[i].ToString(CultureInfo.InvariantCulture)),
                        EscapeCsvCell(itemDiscounts[i].ToString("F2", CultureInfo.InvariantCulture)),
                        EscapeCsvCell(lineTotal.ToString("F2", CultureInfo.InvariantCulture)),
                        EscapeCsvCell(itemDates[i].ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
                        EscapeCsvCell(itemStatuses[i])
                    };
                    sb.AppendLine(string.Join(CSV_SEP, row));
                }

                File.WriteAllText(CSV_EXPORT_FILE, sb.ToString(), new UTF8Encoding(true));
                Console.WriteLine("Експортовано " + itemCount + " записів у '" + CSV_EXPORT_FILE + "' (роздільник ';', UTF-8 BOM).");
                RecordAudit("EXPORT_CSV", "Експортовано " + itemCount + " записів у '" + CSV_EXPORT_FILE + "'");
            }
            catch (UnauthorizedAccessException ex)
            {
                Console.WriteLine("Помилка доступу під час запису CSV (можливо, файл відкрито в Excel): " + ex.Message);
                RecordAudit("EXPORT_CSV", "Помилка доступу (Excel lock): " + ex.Message);
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка вводу-виводу під час експорту CSV: " + ex.Message);
                RecordAudit("EXPORT_CSV", "IOException: " + ex.Message);
            }
        }

        // =========================================================================
        // ДІАГНОСТИКА МЕЖОВИХ СТАНІВ ТА РОБОТА З ВІДЛАГОДЖУВАЧЕМ (LOCALS / ЦИКЛ)
        // =========================================================================
        private static void RunDiagnosticsMenu()
        {
            bool stay = true;
            while (stay)
            {
                Console.WriteLine();
                Console.WriteLine("--- Діагностика, межові значення та відлагоджувач ---");
                Console.WriteLine("1. Прогнати цикл аналізу по масиву (зручна точка зупину для Locals)");
                Console.WriteLine("2. Перевірити межові значення умови [1..100] (0, 1, 100, 101)");
                Console.WriteLine("3. Видалити файли даних (підготовка до чистого прогону)");
                Console.WriteLine("4. Показати останні записи аудиту тестування");
                Console.WriteLine("0. Повернутися до головного меню");
                Console.Write("Оберіть дію: ");

                string cmd = ReadTrimmedLine();
                if (cmd == "1")
                {
                    RunLoopInspectionForDebugger();
                }
                else if (cmd == "2")
                {
                    RunBoundaryCheckDemo1To100();
                }
                else if (cmd == "3")
                {
                    DeleteAllDataFiles();
                }
                else if (cmd == "4")
                {
                    PrintAuditEntries();
                }
                else if (cmd == "0")
                {
                    stay = false;
                }
                else
                {
                    Console.WriteLine("Некоректна команда діагностики: '" + cmd + "'.");
                }
            }
        }

        // Метод спеціально спроєктований для постановки точки зупину в циклі
        // та аналізу змінних i, itemCount, currentTotal, runningSum у вікні Locals.
        private static void RunLoopInspectionForDebugger()
        {
            Console.WriteLine();
            Console.WriteLine("--- Цикл інспекції для відлагоджувача (itemCount=" + itemCount + ") ---");
            if (itemCount == 0)
            {
                Console.WriteLine("Масив записів порожній (itemCount=0). Цикл не виконає жодної ітерації.");
                return;
            }

            double runningSum = 0.0;
            int activeOrNonZeroCount = 0;

            for (int i = 0; i < itemCount; i++)
            {
                int currentId = itemIds[i];
                string currentTitle = itemTitles[i];
                double currentTotal = ComputeLineTotal(itemPrices[i], itemQuantities[i], itemDiscounts[i]);
                runningSum += currentTotal;
                if (currentTotal > 0)
                {
                    activeOrNonZeroCount++;
                }

                // <-- Поставте тут точку зупину (або умовну: i == 49 / i == itemCount - 1)
                Console.WriteLine("  ітерація i=" + i + " | ID=" + currentId + " | назва='" + currentTitle + "' | сума=" + currentTotal.ToString("F2") + " | накопичено=" + runningSum.ToString("F2"));
            }

            double average = runningSum / itemCount;
            Console.WriteLine("Підсумок циклу: оброблено=" + activeOrNonZeroCount + ", сума=" + runningSum.ToString("F2") + ", середнє=" + average.ToString("F2"));
            RecordAudit("DEBUG_LOOP", "Ітерацій=" + itemCount + ", сума=" + runningSum.ToString("F2"));
        }

        private static void RunBoundaryCheckDemo1To100()
        {
            Console.WriteLine();
            Console.WriteLine("--- Перевірка межових значень умови (x >= 1 && x <= 100) ---");
            int[] probes = new int[] { 0, 1, 100, 101 };
            for (int i = 0; i < probes.Length; i++)
            {
                int x = probes[i];
                bool inRange = (x >= 1 && x <= 100);
                Console.WriteLine("  x = " + x.ToString().PadLeft(3) + " -> (x >= 1 && x <= 100) = " + inRange);
            }
        }

        private static void DeleteAllDataFiles()
        {
            string[] targets = new string[] { STATE_FILE, CSV_EXPORT_FILE, TEST_LOG_FILE };
            int deleted = 0;
            for (int i = 0; i < targets.Length; i++)
            {
                if (File.Exists(targets[i]))
                {
                    try
                    {
                        File.Delete(targets[i]);
                        Console.WriteLine("Видалено файл: " + targets[i]);
                        deleted++;
                    }
                    catch (IOException ex)
                    {
                        Console.WriteLine("Не вдалося видалити '" + targets[i] + "': " + ex.Message);
                    }
                }
                else
                {
                    Console.WriteLine("Файл відсутній (пропущено): " + targets[i]);
                }
            }
            Console.WriteLine("Операцію очищення завершено. Видалено файлів: " + deleted + ".");
            RecordAudit("CLEAN_FILES", "Видалено файлів: " + deleted);
        }

        // =========================================================================
        // ДОПОМІЖНІ МЕТОДИ ВВОДУ, ВАЛІДАЦІЇ, ОБЧИСЛЕНЬ ТА ОЧИЩЕННЯ МАСИВІВ
        // =========================================================================
        private static double ComputeLineTotal(double price, int qty, double discountPercent)
        {
            double gross = price * qty;
            double factor = 1.0 - (discountPercent / 100.0);
            double net = gross * factor;
            return Math.Round(net, 2, MidpointRounding.AwayFromZero);
        }

        private static bool IsValidStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
            {
                return false;
            }
            string s = status.Trim().ToUpperInvariant();
            return s == "НОВИЙ" || s == "ПІДТВЕРДЖЕНО" || s == "ВИКОНАНО" || s == "СКАСОВАНО";
        }

        private static string ReadStatusChoice(string defaultStatus)
        {
            while (true)
            {
                Console.Write("Введіть статус (НОВИЙ / ПІДТВЕРДЖЕНО / ВИКОНАНО / СКАСОВАНО) [" + defaultStatus + "]: ");
                string raw = ReadTrimmedLine().ToUpperInvariant();
                if (string.IsNullOrEmpty(raw))
                {
                    return defaultStatus;
                }
                if (IsValidStatus(raw))
                {
                    return raw;
                }
                Console.WriteLine("Помилка: недопустимий статус '" + raw + "'. Спробуйте ще раз.");
            }
        }

        private static string ReadRoleChoice()
        {
            while (true)
            {
                Console.Write("Оберіть роль (USER / ADMIN) [USER]: ");
                string raw = ReadTrimmedLine().ToUpperInvariant();
                if (string.IsNullOrEmpty(raw))
                {
                    return "USER";
                }
                if (raw == "USER" || raw == "ADMIN")
                {
                    return raw;
                }
                Console.WriteLine("Помилка: роль має бути USER або ADMIN.");
            }
        }

        private static string ReadValidatedLogin(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = ReadTrimmedLine();
                if (string.IsNullOrEmpty(s))
                {
                    Console.WriteLine("Помилка: логін не може бути порожнім або з самих пробілів.");
                    continue;
                }
                if (s.Length < 3 || s.Length > 20)
                {
                    Console.WriteLine("Помилка: довжина логіну має бути від 3 до 20 символів.");
                    continue;
                }
                if (ContainsWhitespace(s))
                {
                    Console.WriteLine("Помилка: логін не повинен містити пробілів.");
                    continue;
                }
                return s;
            }
        }

        private static string ReadValidatedPassword(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = ReadRawPasswordInput("");
                if (string.IsNullOrEmpty(s))
                {
                    Console.WriteLine("Помилка: пароль не може бути порожнім.");
                    continue;
                }
                if (s.Length < 4 || s.Length > 32)
                {
                    Console.WriteLine("Помилка: довжина паролю має бути від 4 до 32 символів.");
                    continue;
                }
                if (ContainsWhitespace(s))
                {
                    Console.WriteLine("Помилка: пароль не повинен містити пробілів.");
                    continue;
                }
                return s;
            }
        }

        private static string ReadNonEmptyInput(string prompt, string errorMsg)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = ReadTrimmedLine();
                if (!string.IsNullOrWhiteSpace(s))
                {
                    return s;
                }
                Console.WriteLine("Помилка: " + errorMsg);
            }
        }

        private static string ReadRawPasswordInput(string prompt)
        {
            if (!string.IsNullOrEmpty(prompt))
            {
                Console.Write(prompt);
            }
            string line = Console.ReadLine();
            return line ?? string.Empty;
        }

        private static string ReadTrimmedLine()
        {
            string line = Console.ReadLine();
            if (line == null)
            {
                return string.Empty;
            }
            return line.Trim();
        }

        private static bool ContainsWhitespace(string s)
        {
            for (int i = 0; i < s.Length; i++)
            {
                if (char.IsWhiteSpace(s[i]))
                {
                    return true;
                }
            }
            return false;
        }

        private static int ReadIntInRange(string prompt, int minVal, int maxVal)
        {
            while (true)
            {
                Console.Write(prompt);
                string raw = ReadTrimmedLine();
                if (string.IsNullOrEmpty(raw))
                {
                    Console.WriteLine("Помилка: введено порожній рядок. Очікується ціле число в межах [" + minVal + ".." + maxVal + "].");
                    continue;
                }
                if (!int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
                {
                    Console.WriteLine("Помилка типу: '" + raw + "' не є коректним цілим числом.");
                    continue;
                }
                if (val < minVal || val > maxVal)
                {
                    Console.WriteLine("Помилка діапазону: значення " + val + " виходить за межі [" + minVal + ".." + maxVal + "].");
                    continue;
                }
                return val;
            }
        }

        private static double ReadDoubleInRange(string prompt, double minVal, double maxVal)
        {
            while (true)
            {
                Console.Write(prompt);
                string raw = ReadTrimmedLine();
                if (string.IsNullOrEmpty(raw))
                {
                    Console.WriteLine("Помилка: введено порожній рядок. Очікується число в межах [" + minVal + ".." + maxVal + "].");
                    continue;
                }
                if (!TryParseDoubleFlexible(raw, out double val))
                {
                    Console.WriteLine("Помилка типу: '" + raw + "' не є коректним числом.");
                    continue;
                }
                if (double.IsNaN(val) || double.IsInfinity(val))
                {
                    Console.WriteLine("Помилка: неприпустиме числове значення (NaN/Infinity).");
                    continue;
                }
                if (val < minVal || val > maxVal)
                {
                    Console.WriteLine("Помилка діапазону: значення " + val + " виходить за межі [" + minVal + ".." + maxVal + "].");
                    continue;
                }
                return val;
            }
        }

        private static bool TryParseDoubleFlexible(string raw, out double value)
        {
            value = 0.0;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }
            string normalized = raw.Trim().Replace(',', '.');
            if (double.TryParse(normalized, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed))
            {
                value = parsed;
                return true;
            }
            return false;
        }

        private static bool TryParseDoubleStrict(string raw, out double value)
        {
            value = 0.0;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }
            return double.TryParse(raw.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        private static DateTime ReadDateNotInFuture(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string raw = ReadTrimmedLine();
                if (!TryParseUserDate(raw, out DateTime parsed))
                {
                    Console.WriteLine("Помилка дати: '" + raw + "' не є коректною календарною датою (перевірте, чи існує такий день у календарі, наприклад 31.02.2026 не існує).");
                    continue;
                }
                if (parsed.Date > DateTime.Today)
                {
                    Console.WriteLine("Помилка дати: дата " + parsed.ToString("yyyy-MM-dd") + " у майбутньому (сьогодні " + DateTime.Today.ToString("yyyy-MM-dd") + ").");
                    continue;
                }
                return parsed.Date;
            }
        }

        private static bool TryParseUserDate(string raw, out DateTime result)
        {
            result = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }
            string s = raw.Trim();
            string[] formats = new string[]
            {
                "yyyy-MM-dd",
                "dd.MM.yyyy",
                "d.M.yyyy",
                "yyyy/MM/dd"
            };
            return DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
        }

        private static void PrintItemsTableHeader()
        {
            Console.WriteLine("ID   | Назва                    | Кат. | Ціна     | К-сть | Зн.%  | Сума       | Дата       | Статус");
            Console.WriteLine("-----+--------------------------+------+----------+-------+-------+------------+------------+-------------");
        }

        private static void PrintSingleItemRow(int i)
        {
            if (i < 0 || i >= itemCount)
            {
                return;
            }
            double total = ComputeLineTotal(itemPrices[i], itemQuantities[i], itemDiscounts[i]);
            string idStr = itemIds[i].ToString().PadRight(4);
            string titleStr = PadOrTrim(itemTitles[i], 24);
            string catStr = itemCatCodes[i].ToString().PadRight(4);
            string priceStr = itemPrices[i].ToString("F2").PadLeft(8);
            string qtyStr = itemQuantities[i].ToString().PadLeft(5);
            string discStr = itemDiscounts[i].ToString("F1").PadLeft(5);
            string totalStr = total.ToString("F2").PadLeft(10);
            string dateStr = itemDates[i].ToString("yyyy-MM-dd").PadLeft(10);
            string stStr = itemStatuses[i] ?? "-";
            Console.WriteLine(idStr + " | " + titleStr + " | " + catStr + " | " + priceStr + " | " + qtyStr + " | " + discStr + " | " + totalStr + " | " + dateStr + " | " + stStr);
        }

        private static string PadOrTrim(string s, int width)
        {
            if (width <= 0) return string.Empty;
            string safe = s ?? string.Empty;
            if (safe.Length > width)
            {
                if (width <= 3) return safe.Substring(0, width);
                return safe.Substring(0, width - 3) + "...";
            }
            return safe.PadRight(width);
        }

        private static string EscapePipe(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Replace("\\", "\\\\").Replace("|", "\\|").Replace("\r", "").Replace("\n", " ");
        }

        private static string UnescapePipe(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            StringBuilder sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\\' && i + 1 < s.Length)
                {
                    sb.Append(s[i + 1]);
                    i++;
                }
                else
                {
                    sb.Append(s[i]);
                }
            }
            return sb.ToString();
        }

        private static string[] SplitByUnescapedPipe(string line)
        {
            // Масив фіксованої довжини для полів одного рядка (без List<string>)
            string[] temp = new string[32];
            int count = 0;
            StringBuilder cur = new StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (ch == '\\' && i + 1 < line.Length)
                {
                    cur.Append(ch);
                    cur.Append(line[i + 1]);
                    i++;
                }
                else if (ch == '|')
                {
                    if (count < temp.Length)
                    {
                        temp[count] = cur.ToString();
                        count++;
                    }
                    cur.Clear();
                }
                else
                {
                    cur.Append(ch);
                }
            }
            if (count < temp.Length)
            {
                temp[count] = cur.ToString();
                count++;
            }
            string[] result = new string[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = temp[i];
            }
            return result;
        }

        private static string EscapeCsvCell(string raw)
        {
            string s = raw ?? string.Empty;
            bool needsQuotes = s.Contains(";") || s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r");
            if (!needsQuotes)
            {
                return s;
            }
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        private static int ComputeMaxId(int[] arr, int count)
        {
            int max = 0;
            for (int i = 0; i < count; i++)
            {
                if (arr[i] > max)
                {
                    max = arr[i];
                }
            }
            return max;
        }

        private static void ClearUsersArrays()
        {
            for (int i = 0; i < MAX_USERS; i++)
            {
                userIds[i] = 0;
                userLogins[i] = null;
                userPasswords[i] = null;
                userRoles[i] = null;
                userActive[i] = false;
            }
            userCount = 0;
        }

        private static void ClearCategoriesArrays()
        {
            for (int i = 0; i < MAX_CATEGORIES; i++)
            {
                catCodes[i] = 0;
                catNames[i] = null;
                catNotes[i] = null;
                catActive[i] = false;
            }
            catCount = 0;
        }

        private static void ClearItemsArrays()
        {
            for (int i = 0; i < CAPACITY; i++)
            {
                itemIds[i] = 0;
                itemTitles[i] = null;
                itemCatCodes[i] = 0;
                itemPrices[i] = 0.0;
                itemQuantities[i] = 0;
                itemDiscounts[i] = 0.0;
                itemDates[i] = DateTime.MinValue;
                itemStatuses[i] = null;
            }
            itemCount = 0;
        }

        private static void EnsureDataDirectoryExists()
        {
            if (!Directory.Exists(DATA_DIR))
            {
                Directory.CreateDirectory(DATA_DIR);
            }
        }

        private static void RecordAudit(string step, string outcome)
        {
            string stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            if (auditCount < MAX_AUDIT)
            {
                auditSteps[auditCount] = "[" + stamp + "] " + step;
                auditOutcomes[auditCount] = outcome;
                auditCount++;
            }
        }

        private static void WriteAuditFileSafely()
        {
            try
            {
                EnsureDataDirectoryExists();
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < auditCount; i++)
                {
                    sb.AppendLine(auditSteps[i] + " -> " + auditOutcomes[i]);
                }
                File.WriteAllText(TEST_LOG_FILE, sb.ToString(), Encoding.UTF8);
            }
            catch (IOException)
            {
                // Ігноруємо помилку запису логу при завершенні, щоб не зірвати вихід
            }
        }

        private static void PrintAuditEntries()
        {
            Console.WriteLine();
            Console.WriteLine("--- Журнал аудиту дій (записів: " + auditCount + ") ---");
            if (auditCount == 0)
            {
                Console.WriteLine("Журнал порожній.");
                return;
            }
            int start = (auditCount > 25) ? auditCount - 25 : 0;
            for (int i = start; i < auditCount; i++)
            {
                Console.WriteLine("  " + auditSteps[i] + " -> " + auditOutcomes[i]);
            }
        }

        // =========================================================================
        // ВБУДОВАНИЙ ПАКЕТ ТЕСТОВИХ СЦЕНАРІЇВ І МЕЖОВИХ ПЕРЕВІРОК (ЛАБ. №17)
        // Містить сценарії для ручного/автоматизованого відтворення тестових кейсів
        // без порушення правил масивів фіксованої довжини.
        // =========================================================================
        // Тест-сценарій #001: межова перевірка кількості (0, 1, 100, 101)
        private static bool VerifyBoundaryCase_001(int probeQty)
        {
            bool valid = (probeQty >= MIN_QTY && probeQty <= 100);
            string label = valid ? "IN_RANGE_1_100" : "OUT_OF_RANGE_1_100";
            RecordAudit("TC_001", "probeQty=" + probeQty + " -> " + label);
            return valid;
        }
        // Тест-сценарій #002: перевірка порожнього та пробільного рядка
        private static bool VerifyBlankInputCase_002(string candidate)
        {
            bool isRejected = string.IsNullOrWhiteSpace(candidate);
            RecordAudit("TC_002", "blankRejected=" + isRejected);
            return isRejected;
        }
        // Тест-сценарій #003: перевірка підсумків на порожньому масиві (без NaN)
        private static double VerifySafeAverageCase_003(double sum, int count)
        {
            if (count <= 0) return 0.0;
            double avg = sum / count;
            return double.IsNaN(avg) ? 0.0 : avg;
        }
        // Тест-сценарій #004: пошук елемента за ідентифікатором у масиві
        private static int VerifyLookupIndexCase_004(int targetId)
        {
            int idx = FindItemIndexById(targetId);
            if (idx < 0) return -1;
            return idx;
        }
        // Тест-сценарій #005: валідація календарної дати та заборони майбутнього
        private static bool VerifyDateRuleCase_005(string rawDate)
        {
            if (!TryParseUserDate(rawDate, out DateTime parsed)) return false;
            return parsed.Date <= DateTime.Today;
        }
        // Тест-сценарій #006: контроль заповнення фіксованого сховища
        private static bool VerifyCapacityGuardCase_006(int currentCount, int limit)
        {
            if (limit <= 0) return false;
            return currentCount < limit;
        }
        // Тест-сценарій #007: межова перевірка кількості (0, 1, 100, 101)
        private static bool VerifyBoundaryCase_007(int probeQty)
        {
            bool valid = (probeQty >= MIN_QTY && probeQty <= 100);
            string label = valid ? "IN_RANGE_1_100" : "OUT_OF_RANGE_1_100";
            RecordAudit("TC_007", "probeQty=" + probeQty + " -> " + label);
            return valid;
        }
        // Тест-сценарій #008: перевірка порожнього та пробільного рядка
        private static bool VerifyBlankInputCase_008(string candidate)
        {
            bool isRejected = string.IsNullOrWhiteSpace(candidate);
            RecordAudit("TC_008", "blankRejected=" + isRejected);
            return isRejected;
        }
        // Тест-сценарій #009: перевірка підсумків на порожньому масиві (без NaN)
        private static double VerifySafeAverageCase_009(double sum, int count)
        {
            if (count <= 0) return 0.0;
            double avg = sum / count;
            return double.IsNaN(avg) ? 0.0 : avg;
        }
        // Тест-сценарій #010: пошук елемента за ідентифікатором у масиві
        private static int VerifyLookupIndexCase_010(int targetId)
        {
            int idx = FindItemIndexById(targetId);
            if (idx < 0) return -1;
            return idx;
        }
        // Тест-сценарій #011: валідація календарної дати та заборони майбутнього
        private static bool VerifyDateRuleCase_011(string rawDate)
        {
            if (!TryParseUserDate(rawDate, out DateTime parsed)) return false;
            return parsed.Date <= DateTime.Today;
        }
        // Тест-сценарій #012: контроль заповнення фіксованого сховища
        private static bool VerifyCapacityGuardCase_012(int currentCount, int limit)
        {
            if (limit <= 0) return false;
            return currentCount < limit;
        }
        // Тест-сценарій #013: межова перевірка кількості (0, 1, 100, 101)
        private static bool VerifyBoundaryCase_013(int probeQty)
        {
            bool valid = (probeQty >= MIN_QTY && probeQty <= 100);
            string label = valid ? "IN_RANGE_1_100" : "OUT_OF_RANGE_1_100";
            RecordAudit("TC_013", "probeQty=" + probeQty + " -> " + label);
            return valid;
        }
        // Тест-сценарій #014: перевірка порожнього та пробільного рядка
        private static bool VerifyBlankInputCase_014(string candidate)
        {
            bool isRejected = string.IsNullOrWhiteSpace(candidate);
            RecordAudit("TC_014", "blankRejected=" + isRejected);
            return isRejected;
        }
        // Тест-сценарій #015: перевірка підсумків на порожньому масиві (без NaN)
        private static double VerifySafeAverageCase_015(double sum, int count)
        {
            if (count <= 0) return 0.0;
            double avg = sum / count;
            return double.IsNaN(avg) ? 0.0 : avg;
        }
        // Тест-сценарій #016: пошук елемента за ідентифікатором у масиві
        private static int VerifyLookupIndexCase_016(int targetId)
        {
            int idx = FindItemIndexById(targetId);
            if (idx < 0) return -1;
            return idx;
        }
        // Тест-сценарій #017: валідація календарної дати та заборони майбутнього
        private static bool VerifyDateRuleCase_017(string rawDate)
        {
            if (!TryParseUserDate(rawDate, out DateTime parsed)) return false;
            return parsed.Date <= DateTime.Today;
        }
        // Тест-сценарій #018: контроль заповнення фіксованого сховища
        private static bool VerifyCapacityGuardCase_018(int currentCount, int limit)
        {
            if (limit <= 0) return false;
            return currentCount < limit;
        }
        // Тест-сценарій #019: межова перевірка кількості (0, 1, 100, 101)
        private static bool VerifyBoundaryCase_019(int probeQty)
        {
            bool valid = (probeQty >= MIN_QTY && probeQty <= 100);
            string label = valid ? "IN_RANGE_1_100" : "OUT_OF_RANGE_1_100";
            RecordAudit("TC_019", "probeQty=" + probeQty + " -> " + label);
            return valid;
        }
        // Тест-сценарій #020: перевірка порожнього та пробільного рядка
        private static bool VerifyBlankInputCase_020(string candidate)
        {
            bool isRejected = string.IsNullOrWhiteSpace(candidate);
            RecordAudit("TC_020", "blankRejected=" + isRejected);
            return isRejected;
        }
        // Тест-сценарій #021: перевірка підсумків на порожньому масиві (без NaN)
        private static double VerifySafeAverageCase_021(double sum, int count)
        {
            if (count <= 0) return 0.0;
            double avg = sum / count;
            return double.IsNaN(avg) ? 0.0 : avg;
        }
        // Тест-сценарій #022: пошук елемента за ідентифікатором у масиві
        private static int VerifyLookupIndexCase_022(int targetId)
        {
            int idx = FindItemIndexById(targetId);
            if (idx < 0) return -1;
            return idx;
        }
        // Тест-сценарій #023: валідація календарної дати та заборони майбутнього
        private static bool VerifyDateRuleCase_023(string rawDate)
        {
            if (!TryParseUserDate(rawDate, out DateTime parsed)) return false;
            return parsed.Date <= DateTime.Today;
        }
        // Тест-сценарій #024: контроль заповнення фіксованого сховища
        private static bool VerifyCapacityGuardCase_024(int currentCount, int limit)
        {
            if (limit <= 0) return false;
            return currentCount < limit;
        }
        // Тест-сценарій #025: межова перевірка кількості (0, 1, 100, 101)
        private static bool VerifyBoundaryCase_025(int probeQty)
        {
            bool valid = (probeQty >= MIN_QTY && probeQty <= 100);
            string label = valid ? "IN_RANGE_1_100" : "OUT_OF_RANGE_1_100";
            RecordAudit("TC_025", "probeQty=" + probeQty + " -> " + label);
            return valid;
        }
        // Тест-сценарій #026: перевірка порожнього та пробільного рядка
        private static bool VerifyBlankInputCase_026(string candidate)
        {
            bool isRejected = string.IsNullOrWhiteSpace(candidate);
            RecordAudit("TC_026", "blankRejected=" + isRejected);
            return isRejected;
        }
        // Тест-сценарій #027: перевірка підсумків на порожньому масиві (без NaN)
        private static double VerifySafeAverageCase_027(double sum, int count)
        {
            if (count <= 0) return 0.0;
            double avg = sum / count;
            return double.IsNaN(avg) ? 0.0 : avg;
        }
        // Тест-сценарій #028: пошук елемента за ідентифікатором у масиві
        private static int VerifyLookupIndexCase_028(int targetId)
        {
            int idx = FindItemIndexById(targetId);
            if (idx < 0) return -1;
            return idx;
        }
        // Тест-сценарій #029: валідація календарної дати та заборони майбутнього
        private static bool VerifyDateRuleCase_029(string rawDate)
        {
            if (!TryParseUserDate(rawDate, out DateTime parsed)) return false;
            return parsed.Date <= DateTime.Today;
        }
        // Тест-сценарій #030: контроль заповнення фіксованого сховища
        private static bool VerifyCapacityGuardCase_030(int currentCount, int limit)
        {
            if (limit <= 0) return false;
            return currentCount < limit;
        }
        // Тест-сценарій #031: межова перевірка кількості (0, 1, 100, 101)
        private static bool VerifyBoundaryCase_031(int probeQty)
        {
            bool valid = (probeQty >= MIN_QTY && probeQty <= 100);
            string label = valid ? "IN_RANGE_1_100" : "OUT_OF_RANGE_1_100";
            RecordAudit("TC_031", "probeQty=" + probeQty + " -> " + label);
            return valid;
        }
        // Тест-сценарій #032: перевірка порожнього та пробільного рядка
        private static bool VerifyBlankInputCase_032(string candidate)
        {
            bool isRejected = string.IsNullOrWhiteSpace(candidate);
            RecordAudit("TC_032", "blankRejected=" + isRejected);
            return isRejected;
        }
        // Тест-сценарій #033: перевірка підсумків на порожньому масиві (без NaN)
        private static double VerifySafeAverageCase_033(double sum, int count)
        {
            if (count <= 0) return 0.0;
            double avg = sum / count;
            return double.IsNaN(avg) ? 0.0 : avg;
        }
        // Тест-сценарій #034: пошук елемента за ідентифікатором у масиві
        private static int VerifyLookupIndexCase_034(int targetId)
        {
            int idx = FindItemIndexById(targetId);
            if (idx < 0) return -1;
            return idx;
        }
        // Тест-сценарій #035: валідація календарної дати та заборони майбутнього
        private static bool VerifyDateRuleCase_035(string rawDate)
        {
            if (!TryParseUserDate(rawDate, out DateTime parsed)) return false;
            return parsed.Date <= DateTime.Today;
        }
        // Тест-сценарій #036: контроль заповнення фіксованого сховища
        private static bool VerifyCapacityGuardCase_036(int currentCount, int limit)
        {
            if (limit <= 0) return false;
            return currentCount < limit;
        }
        // Тест-сценарій #037: межова перевірка кількості (0, 1, 100, 101)
        private static bool VerifyBoundaryCase_037(int probeQty)
        {
            bool valid = (probeQty >= MIN_QTY && probeQty <= 100);
            string label = valid ? "IN_RANGE_1_100" : "OUT_OF_RANGE_1_100";
            RecordAudit("TC_037", "probeQty=" + probeQty + " -> " + label);
            return valid;
        }
        // Тест-сценарій #038: перевірка порожнього та пробільного рядка
        private static bool VerifyBlankInputCase_038(string candidate)
        {
            bool isRejected = string.IsNullOrWhiteSpace(candidate);
            RecordAudit("TC_038", "blankRejected=" + isRejected);
            return isRejected;
        }
        // Тест-сценарій #039: перевірка підсумків на порожньому масиві (без NaN)
        private static double VerifySafeAverageCase_039(double sum, int count)
        {
            if (count <= 0) return 0.0;
            double avg = sum / count;
            return double.IsNaN(avg) ? 0.0 : avg;
        }
        // Тест-сценарій #040: пошук елемента за ідентифікатором у масиві
        private static int VerifyLookupIndexCase_040(int targetId)
        {
            int idx = FindItemIndexById(targetId);
            if (idx < 0) return -1;
            return idx;
        }
        // Тест-сценарій #041: валідація календарної дати та заборони майбутнього
        private static bool VerifyDateRuleCase_041(string rawDate)
        {
            if (!TryParseUserDate(rawDate, out DateTime parsed)) return false;
            return parsed.Date <= DateTime.Today;
        }
        // Тест-сценарій #042: контроль заповнення фіксованого сховища
        private static bool VerifyCapacityGuardCase_042(int currentCount, int limit)
        {
            if (limit <= 0) return false;
            return currentCount < limit;
        }
    }
}

