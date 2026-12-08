using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace BikeRentalProject
{
    internal static class Program
    {
        internal const int RentalCapacity = 100;
        internal const int ModelCapacity = 50;
        internal const int UserCapacity = 50;
        internal const string DataFileName = "bikerental_data.txt";
        internal const string CsvFileName = "bikerental_export.csv";

        private static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            int[] modelIds = new int[ModelCapacity];
            string[] modelNames = new string[ModelCapacity];
            bool[] modelActive = new bool[ModelCapacity];
            int modelCount = 0;
            int nextModelId = 1;

            int[] rentalIds = new int[RentalCapacity];
            int[] rentalModelIds = new int[RentalCapacity];
            string[] rentalClients = new string[RentalCapacity];
            DateTime[] rentalDates = new DateTime[RentalCapacity];
            int[] rentalHours = new int[RentalCapacity];
            double[] rentalRates = new double[RentalCapacity];
            double[] rentalDeposits = new double[RentalCapacity];
            bool[] rentalReturned = new bool[RentalCapacity];
            string[] rentalNotes = new string[RentalCapacity];
            int rentalCount = 0;
            int nextRentalId = 1;

            int[] userIds = new int[UserCapacity];
            string[] userLogins = new string[UserCapacity];
            int[] userPasswordHashes = new int[UserCapacity];
            string[] userFullNames = new string[UserCapacity];
            string[] userRoles = new string[UserCapacity];
            bool[] userActive = new bool[UserCapacity];
            int userCount = 0;
            int nextUserId = 1;

            SeedInitialData(
                modelIds, modelNames, modelActive, ref modelCount, ref nextModelId,
                rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours,
                rentalRates, rentalDeposits, rentalReturned, rentalNotes, ref rentalCount, ref nextRentalId,
                userIds, userLogins, userPasswordHashes, userFullNames, userRoles, userActive,
                ref userCount, ref nextUserId);

            while (true)
            {
                int currentUser = AuthenticateLoop(
                    userIds, userLogins, userPasswordHashes, userFullNames, userRoles, userActive,
                    ref userCount, ref nextUserId, out bool exitProgram);
                if (exitProgram) break;
                if (currentUser < 0 || currentUser >= userCount) continue;

                RunRoleSession(
                    currentUser,
                    modelIds, modelNames, modelActive, ref modelCount, ref nextModelId,
                    rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours,
                    rentalRates, rentalDeposits, rentalReturned, rentalNotes, ref rentalCount, ref nextRentalId,
                    userIds, userLogins, userPasswordHashes, userFullNames, userRoles, userActive,
                    ref userCount, ref nextUserId,
                    out bool logout, out bool exitFromMenu);

                if (exitFromMenu) break;
                if (logout)
                {
                    Console.Clear();
                    Console.WriteLine("Вихід з облікового запису виконано.");
                    PauseScreen();
                }
            }

            Console.Clear();
            Console.WriteLine("Роботу програми «Прокат велосипедів» завершено.");
        }

        private static void RunRoleSession(
            int userIdx,
            int[] modelIds, string[] modelNames, bool[] modelActive, ref int modelCount, ref int nextModelId,
            int[] rentalIds, int[] rentalModelIds, string[] rentalClients, DateTime[] rentalDates,
            int[] rentalHours, double[] rentalRates, double[] rentalDeposits, bool[] rentalReturned,
            string[] rentalNotes, ref int rentalCount, ref int nextRentalId,
            int[] userIds, string[] userLogins, int[] userPasswordHashes, string[] userFullNames,
            string[] userRoles, bool[] userActive, ref int userCount, ref int nextUserId,
            out bool logout, out bool exitProgram)
        {
            logout = false;
            exitProgram = false;
            bool isAdmin = NormalizeLowerTrim(userRoles[userIdx]) == "адміністратор";

            while (true)
            {
                Console.Clear();
                Console.WriteLine("=================================================================");
                Console.WriteLine("             ПРОКАТ ВЕЛОСИПЕДІВ — ГОЛОВНЕ МЕНЮ                  ");
                Console.WriteLine($"Користувач: {userLogins[userIdx]} ({userFullNames[userIdx]}) | Роль: {userRoles[userIdx]}");
                Console.WriteLine("=================================================================");
                Console.WriteLine("1 — показати всі видачі          6 — зведена таблиця (модель × день)");
                Console.WriteLine("2 — додати видачу [адмін]        7 — зберегти у файл [адмін]");
                Console.WriteLine("3 — знайти видачу                8 — завантажити з файлу [адмін]");
                Console.WriteLine("4 — змінити видачу [адмін]       9 — експорт / імпорт CSV");
                Console.WriteLine("5 — видалити видачу [адмін]      10 — довідник моделей [адмін]");
                Console.WriteLine("11 — змінити пароль              12 — дослід ASCII/Unicode/UTF-8");
                Console.WriteLine("13 — таблиця тестів              14 — користувачі системи [адмін]");
                Console.WriteLine("15 — вийти з акаунта             0 — вихід з програми");
                Console.WriteLine("-----------------------------------------------------------------");

                string choice = ReadMenuChoice("Ваш вибір: ");
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        ShowAllRentals(rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours, rentalRates, rentalDeposits, rentalReturned, rentalNotes, rentalCount, modelIds, modelNames, modelCount);
                        PauseScreen();
                        break;
                    case "2":
                        if (!CheckAdmin(isAdmin)) { PauseScreen(); break; }
                        AddRental(rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours, rentalRates, rentalDeposits, rentalReturned, rentalNotes, ref rentalCount, ref nextRentalId, RentalCapacity, modelIds, modelNames, modelActive, modelCount);
                        PauseScreen();
                        break;
                    case "3":
                        SearchRentals(rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours, rentalRates, rentalDeposits, rentalReturned, rentalNotes, rentalCount, modelIds, modelNames, modelCount);
                        PauseScreen();
                        break;
                    case "4":
                        if (!CheckAdmin(isAdmin)) { PauseScreen(); break; }
                        EditRental(rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours, rentalRates, rentalDeposits, rentalReturned, rentalNotes, rentalCount, modelIds, modelNames, modelActive, modelCount);
                        PauseScreen();
                        break;
                    case "5":
                        if (!CheckAdmin(isAdmin)) { PauseScreen(); break; }
                        DeleteRental(rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours, rentalRates, rentalDeposits, rentalReturned, rentalNotes, ref rentalCount, modelIds, modelNames, modelCount);
                        PauseScreen();
                        break;
                    case "6":
                        ShowPivotTable(rentalModelIds, rentalDates, rentalHours, rentalRates, rentalCount, modelIds, modelNames, modelCount);
                        PauseScreen();
                        break;
                    case "7":
                        if (!CheckAdmin(isAdmin)) { PauseScreen(); break; }
                        SaveData(DataFileName, modelIds, modelNames, modelActive, modelCount, nextModelId, rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours, rentalRates, rentalDeposits, rentalReturned, rentalNotes, rentalCount, nextRentalId, userIds, userLogins, userPasswordHashes, userFullNames, userRoles, userActive, userCount, nextUserId);
                        PauseScreen();
                        break;
                    case "8":
                        if (!CheckAdmin(isAdmin)) { PauseScreen(); break; }
                        LoadData(DataFileName, modelIds, modelNames, modelActive, ref modelCount, ref nextModelId, ModelCapacity, rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours, rentalRates, rentalDeposits, rentalReturned, rentalNotes, ref rentalCount, ref nextRentalId, RentalCapacity, userIds, userLogins, userPasswordHashes, userFullNames, userRoles, userActive, ref userCount, ref nextUserId, UserCapacity, ref userIdx);
                        isAdmin = NormalizeLowerTrim(userRoles[userIdx]) == "адміністратор";
                        PauseScreen();
                        break;
                    case "9":
                        CsvMenu(isAdmin, CsvFileName, rentalIds, rentalModelIds, rentalClients, rentalDates, rentalHours, rentalRates, rentalDeposits, rentalReturned, rentalNotes, ref rentalCount, ref nextRentalId, RentalCapacity, modelIds, modelNames, modelActive, ref modelCount, ref nextModelId, ModelCapacity);
                        PauseScreen();
                        break;
                    case "10":
                        if (!CheckAdmin(isAdmin)) { PauseScreen(); break; }
                        ManageModels(modelIds, modelNames, modelActive, ref modelCount, ref nextModelId, ModelCapacity);
                        PauseScreen();
                        break;
                    case "11":
                        ChangePassword(userIdx, userLogins, userPasswordHashes, userCount);
                        PauseScreen();
                        break;
                    case "12":
                        EncodingExperiment();
                        PauseScreen();
                        break;
                    case "13":
                        BoundaryTests(rentalCount, RentalCapacity, modelActive, modelCount);
                        PauseScreen();
                        break;
                    case "14":
                        if (!CheckAdmin(isAdmin)) { PauseScreen(); break; }
                        ShowUsers(userIds, userLogins, userPasswordHashes, userFullNames, userRoles, userActive, userCount);
                        PauseScreen();
                        break;
                    case "15":
                        logout = true;
                        return;
                    case "0":
                        exitProgram = true;
                        return;
                    default:
                        Console.WriteLine("Невідомий пункт меню.");
                        PauseScreen();
                        break;
                }
            }
        }

        private static bool CheckAdmin(bool isAdmin)
        {
            if (isAdmin) return true;
            Console.WriteLine("Відмова у доступі: дія доступна лише адміністратору.");
            return false;
        }

        private static int AuthenticateLoop(
            int[] userIds, string[] userLogins, int[] userPasswordHashes, string[] userFullNames,
            string[] userRoles, bool[] userActive, ref int userCount, ref int nextUserId, out bool exitProgram)
        {
            exitProgram = false;
            EnsureFirstAdmin(userIds, userLogins, userPasswordHashes, userFullNames, userRoles, userActive, ref userCount, ref nextUserId);

            while (true)
            {
                Console.Clear();
                Console.WriteLine("=========================================================");
                Console.WriteLine("         ПРОКАТ ВЕЛОСИПЕДІВ — ВХІД У СИСТЕМУ          ");
                Console.WriteLine("=========================================================");
                Console.WriteLine("1 — Увійти");
                Console.WriteLine("2 — Зареєструватися");
                Console.WriteLine("3 — Довідка про вхід та ролі");
                Console.WriteLine("0 — Вихід з програми");
                Console.WriteLine("---------------------------------------------------------");

                string cmd = ReadMenuChoice("Оберіть дію: ");
                Console.WriteLine();

                if (cmd == "0") { exitProgram = true; return -1; }
                if (cmd == "1")
                {
                    int idx = LoginUser(userLogins, userPasswordHashes, userActive, userCount);
                    if (idx >= 0)
                    {
                        Console.WriteLine($"Вітаємо, {userFullNames[idx]} ({userRoles[idx]})!");
                        PauseScreen();
                        return idx;
                    }
                    PauseScreen();
                }
                else if (cmd == "2")
                {
                    RegisterUser(userIds, userLogins, userPasswordHashes, userFullNames, userRoles, userActive, ref userCount, ref nextUserId, UserCapacity);
                    PauseScreen();
                }
                else if (cmd == "3")
                {
                    Console.WriteLine("• Перший адміністратор створюється автоматично при порожньому сховищі.");
                    Console.WriteLine("• Під час реєстрації завжди призначається роль «користувач».");
                    Console.WriteLine("• Пароль вводиться без відображення символів і зберігається як відбиток.");
                    PauseScreen();
                }
                else
                {
                    Console.WriteLine("Некоректний вибір.");
                    PauseScreen();
                }
            }
        }

        private static void EnsureFirstAdmin(
            int[] userIds, string[] userLogins, int[] userPasswordHashes, string[] userFullNames,
            string[] userRoles, bool[] userActive, ref int userCount, ref int nextUserId)
        {
            if (userCount > 0 || UserCapacity <= 0) return;
            userIds[0] = nextUserId++;
            userLogins[0] = "admin";
            userPasswordHashes[0] = PasswordHash("admin123");
            userFullNames[0] = "Коваленко Олександр";
            userRoles[0] = "адміністратор";
            userActive[0] = true;
            userCount = 1;
        }

        internal static int PasswordHash(string password)
        {
            if (password == null) return 0;
            unchecked
            {
                int h = 7;
                for (int i = 0; i < password.Length; i++)
                {
                    h = h * 31 + (int)password[i];
                }
                return h;
            }
        }

        internal static string ReadPassword(string prompt)
        {
            Console.Write(prompt);
            string pwd = string.Empty;
            while (true)
            {
                ConsoleKeyInfo key = Console.ReadKey(true);
                if (key.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    return pwd;
                }
                if (key.Key == ConsoleKey.Backspace)
                {
                    if (pwd.Length > 0)
                    {
                        pwd = pwd.Substring(0, pwd.Length - 1);
                        Console.Write("\\b \\b");
                    }
                    continue;
                }
                if (!char.IsControl(key.KeyChar))
                {
                    pwd += key.KeyChar;
                    Console.Write("*");
                }
            }
        }

        private static bool IsValidLogin(string login)
        {
            if (string.IsNullOrEmpty(login)) return false;
            string t = login.Trim();
            if (t.Length < 3 || t.Length > 24) return false;
            for (int i = 0; i < t.Length; i++)
            {
                if (char.IsWhiteSpace(t[i])) return false;
            }
            return true;
        }

        private static bool RegisterUser(
            int[] userIds, string[] userLogins, int[] userPasswordHashes, string[] userFullNames,
            string[] userRoles, bool[] userActive, ref int userCount, ref int nextUserId, int cap)
        {
            if (userCount >= cap)
            {
                Console.WriteLine("Досягнуто ліміт користувачів.");
                return false;
            }

            string login;
            while (true)
            {
                login = ReadNonEmpty("Логін (3..24 символи, без пробілів): ", 3, 24);
                if (!IsValidLogin(login))
                {
                    Console.WriteLine("Логін має бути 3..24 символи без пробілів.");
                    continue;
                }
                bool taken = false;
                for (int i = 0; i < userCount; i++)
                {
                    if (NormalizeLowerTrim(userLogins[i]) == NormalizeLowerTrim(login))
                    {
                        taken = true;
                        break;
                    }
                }
                if (taken)
                {
                    Console.WriteLine("Такий логін уже існує.");
                    continue;
                }
                break;
            }

            string pwd1, pwd2;
            while (true)
            {
                pwd1 = ReadPassword("Пароль (мін. 4 символи): ");
                if (pwd1.Length < 4)
                {
                    Console.WriteLine("Пароль закороткий.");
                    continue;
                }
                pwd2 = ReadPassword("Повторіть пароль: ");
                if (pwd1 != pwd2)
                {
                    Console.WriteLine("Паролі не збігаються.");
                    continue;
                }
                break;
            }

            string fullName = ReadNonEmpty("Прізвище та ім'я: ", 3, 50);
            int idx = userCount++;
            userIds[idx] = nextUserId++;
            userLogins[idx] = login.Trim();
            userPasswordHashes[idx] = PasswordHash(pwd1);
            userFullNames[idx] = fullName;
            userRoles[idx] = "користувач";
            userActive[idx] = true;

            Console.WriteLine($"Користувача «{userLogins[idx]}» зареєстровано з роллю «користувач».");
            return true;
        }

        private static int LoginUser(string[] logins, int[] hashes, bool[] active, int count)
        {
            string login = ReadNonEmpty("Логін: ", 1, 40);
            string pwd = ReadPassword("Пароль: ");
            int h = PasswordHash(pwd);
            string norm = NormalizeLowerTrim(login);

            for (int i = 0; i < count; i++)
            {
                if (active[i] && NormalizeLowerTrim(logins[i]) == norm && hashes[i] == h)
                {
                    return i;
                }
            }
            Console.WriteLine("Невірний логін або пароль.");
            return -1;
        }

        private static void ChangePassword(int idx, string[] logins, int[] hashes, int count)
        {
            if (idx < 0 || idx >= count) return;
            string cur = ReadPassword("Поточний пароль: ");
            if (PasswordHash(cur) != hashes[idx])
            {
                Console.WriteLine("Поточний пароль невірний.");
                return;
            }
            string n1 = ReadPassword("Новий пароль (мін. 4 символи): ");
            if (n1.Length < 4)
            {
                Console.WriteLine("Новий пароль закороткий.");
                return;
            }
            string n2 = ReadPassword("Повторіть новий пароль: ");
            if (n1 != n2)
            {
                Console.WriteLine("Паролі не збігаються.");
                return;
            }
            hashes[idx] = PasswordHash(n1);
            Console.WriteLine($"Пароль для «{logins[idx]}» оновлено.");
        }

        private static void ShowUsers(int[] ids, string[] logins, int[] hashes, string[] names, string[] roles, bool[] active, int count)
        {
            Console.WriteLine($"{"ID",-4} {"Логін",-15} {"ПІБ",-24} {"Роль",-14} {"Стан",-10} {"Відбиток",-12}");
            Console.WriteLine(new string('-', 86));
            for (int i = 0; i < count; i++)
            {
                Console.WriteLine($"{ids[i],-4} {Trunc(logins[i], 15),-15} {Trunc(names[i], 24),-24} {Trunc(roles[i], 14),-14} {(active[i] ? "акт." : "вимк."),-10} {hashes[i],-12}");
            }
        }

        private static void ManageModels(int[] ids, string[] names, bool[] active, ref int count, ref int nextId, int cap)
        {
            while (true)
            {
                Console.Clear();
                Console.WriteLine("--- Довідник моделей велосипедів ---");
                for (int i = 0; i < count; i++)
                {
                    Console.WriteLine($"{ids[i],-3} | {names[i],-28} | {(active[i] ? "активна" : "вимкнена")}");
                }
                Console.WriteLine("\n1 — додати модель   2 — змінити стан   0 — назад");
                string s = ReadMenuChoice("Вибір: ");
                if (s == "0") return;
                if (s == "1")
                {
                    if (count >= cap) { Console.WriteLine("Ліміт моделей досягнуто."); PauseScreen(); continue; }
                    string n = ReadNonEmpty("Назва моделі: ", 2, 40);
                    int idx = count++;
                    ids[idx] = nextId++;
                    names[idx] = n;
                    active[idx] = true;
                    Console.WriteLine("Модель додано.");
                    PauseScreen();
                }
                else if (s == "2")
                {
                    int code = ReadInt("Код моделі: ", 1, int.MaxValue);
                    int idx = FindById(ids, count, code);
                    if (idx < 0) { Console.WriteLine("Не знайдено."); PauseScreen(); continue; }
                    active[idx] = !active[idx];
                    Console.WriteLine("Стан оновлено.");
                    PauseScreen();
                }
            }
        }

        private static void ShowAllRentals(
            int[] ids, int[] modelIds, string[] clients, DateTime[] dates,
            int[] hours, double[] rates, double[] deposits, bool[] returned, string[] notes, int count,
            int[] dictIds, string[] dictNames, int dictCount)
        {
            if (count == 0) { Console.WriteLine("Записів немає."); return; }
            Console.WriteLine($"{"ID",-4} {"Клієнт",-20} {"Модель",-22} {"Дата",-16} {"Год",-4} {"Тариф",-7} {"Сума",-9} {"Поверн.",-8}");
            Console.WriteLine(new string('-', 108));
            double total = 0;
            for (int i = 0; i < count; i++)
            {
                double sum = hours[i] * rates[i];
                total += sum;
                string mName = GetModelName(dictIds, dictNames, dictCount, modelIds[i]);
                Console.WriteLine($"{ids[i],-4} {Trunc(clients[i], 20),-20} {Trunc(mName, 22),-22} {dates[i].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture),-16} {hours[i],-4} {rates[i],-7:F2} {sum,-9:F2} {(returned[i] ? "так" : "ні"),-8}");
            }
            Console.WriteLine(new string('-', 108));
            Console.WriteLine($"Усього записів: {count} | Загальний виторг: {total:F2} грн");
        }

        private static void AddRental(
            int[] ids, int[] modelIds, string[] clients, DateTime[] dates,
            int[] hours, double[] rates, double[] deposits, bool[] returned, string[] notes,
            ref int count, ref int nextId, int cap,
            int[] dictIds, string[] dictNames, bool[] dictActive, int dictCount)
        {
            if (count >= cap) { Console.WriteLine("Досягнуто ліміт записів."); return; }
            int activeCnt = 0;
            for (int i = 0; i < dictCount; i++) if (dictActive[i]) activeCnt++;
            if (activeCnt == 0) { Console.WriteLine("Немає активних моделей у довіднику."); return; }

            string client = ReadNonEmpty("ПІБ клієнта: ", 2, 60);
            int mId = ReadActiveModel(dictIds, dictNames, dictActive, dictCount);
            DateTime dt = ReadDateNotFuture("Дата й час (dd.MM.yyyy або dd.MM.yyyy HH:mm): ");
            int hrs = ReadInt("Годин (1..240): ", 1, 240);
            double rate = ReadDouble("Тариф/год (10..5000): ", 10, 5000);
            double dep = ReadDouble("Застава (0..50000): ", 0, 50000);
            bool ret = ReadTakNi("Повернуто (так/ні): ");
            string note = ReadNonEmpty("Примітка: ", 1, 50);

            int idx = count++;
            ids[idx] = nextId++;
            modelIds[idx] = mId;
            clients[idx] = client;
            dates[idx] = dt;
            hours[idx] = hrs;
            rates[idx] = rate;
            deposits[idx] = dep;
            returned[idx] = ret;
            notes[idx] = note;
            Console.WriteLine($"Додано запис ID={ids[idx]}, сума: {hrs * rate:F2} грн.");
        }

        private static void EditRental(
            int[] ids, int[] modelIds, string[] clients, DateTime[] dates,
            int[] hours, double[] rates, double[] deposits, bool[] returned, string[] notes, int count,
            int[] dictIds, string[] dictNames, bool[] dictActive, int dictCount)
        {
            if (count == 0) { Console.WriteLine("Немає записів."); return; }
            int targetId = ReadInt("ID запису для зміни: ", 1, int.MaxValue);
            int idx = FindById(ids, count, targetId);
            if (idx < 0) { Console.WriteLine("Запис не знайдено."); return; }

            Console.WriteLine("1 — клієнт, 2 — години, 3 — тариф, 4 — повернуто");
            string c = ReadMenuChoice("Поле: ");
            if (c == "1") clients[idx] = ReadNonEmpty("Новий клієнт: ", 2, 60);
            else if (c == "2") hours[idx] = ReadInt("Нові години (1..240): ", 1, 240);
            else if (c == "3") rates[idx] = ReadDouble("Новий тариф (10..5000): ", 10, 5000);
            else if (c == "4") returned[idx] = ReadTakNi("Повернуто (так/ні): ");
            Console.WriteLine("Оновлено.");
        }

        private static void DeleteRental(
            int[] ids, int[] modelIds, string[] clients, DateTime[] dates,
            int[] hours, double[] rates, double[] deposits, bool[] returned, string[] notes, ref int count,
            int[] dictIds, string[] dictNames, int dictCount)
        {
            if (count == 0) { Console.WriteLine("Немає записів."); return; }
            int targetId = ReadInt("ID запису для видалення: ", 1, int.MaxValue);
            int idx = FindById(ids, count, targetId);
            if (idx < 0) { Console.WriteLine("Запис не знайдено."); return; }
            if (!ReadTakNi($"Видалити запис ID={ids[idx]} ({clients[idx]}) (так/ні)? ")) return;

            for (int i = idx; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                modelIds[i] = modelIds[i + 1];
                clients[i] = clients[i + 1];
                dates[i] = dates[i + 1];
                hours[i] = hours[i + 1];
                rates[i] = rates[i + 1];
                deposits[i] = deposits[i + 1];
                returned[i] = returned[i + 1];
                notes[i] = notes[i + 1];
            }
            count--;
            Console.WriteLine("Запис видалено.");
        }

        private static void SearchRentals(
            int[] ids, int[] modelIds, string[] clients, DateTime[] dates,
            int[] hours, double[] rates, double[] deposits, bool[] returned, string[] notes, int count,
            int[] dictIds, string[] dictNames, int dictCount)
        {
            if (count == 0) { Console.WriteLine("Немає записів."); return; }
            Console.WriteLine("1 — за текстом (клієнт або модель)   2 — за діапазоном суми");
            string m = ReadMenuChoice("Вибір: ");
            if (m == "1")
            {
                string q = NormalizeLowerTrim(ReadNonEmpty("Фрагмент: ", 1, 50));
                int found = 0;
                for (int i = 0; i < count; i++)
                {
                    string mName = GetModelName(dictIds, dictNames, dictCount, modelIds[i]);
                    if (NormalizeLowerTrim(clients[i]).Contains(q) || NormalizeLowerTrim(mName).Contains(q))
                    {
                        found++;
                        Console.WriteLine($"ID={ids[i]} | {clients[i]} | {mName} | {hours[i] * rates[i]:F2} грн");
                    }
                }
                if (found == 0) Console.WriteLine("Нічого не знайдено.");
            }
            else if (m == "2")
            {
                double lo = ReadDouble("Сума від: ", 0, 500000);
                double hi = ReadDouble("Сума до: ", lo, 500000);
                int found = 0;
                for (int i = 0; i < count; i++)
                {
                    double sum = hours[i] * rates[i];
                    if (sum >= lo && sum <= hi)
                    {
                        found++;
                        Console.WriteLine($"ID={ids[i]} | {clients[i]} | {sum:F2} грн");
                    }
                }
                if (found == 0) Console.WriteLine("Нічого не знайдено.");
            }
        }

        private static void ShowPivotTable(
            int[] rModelIds, DateTime[] rDates, int[] rHours, double[] rRates, int rCount,
            int[] mIds, string[] mNames, int mCount)
        {
            if (mCount == 0) { Console.WriteLine("Довідник моделей порожній."); return; }
            int[,] grid = new int[mCount, 7];
            double[] rev = new double[mCount];
            double grandRev = 0;

            for (int i = 0; i < rCount; i++)
            {
                int dow = (int)rDates[i].DayOfWeek;
                int col = dow == 0 ? 6 : dow - 1;
                int mIdx = FindById(mIds, mCount, rModelIds[i]);
                double sum = rHours[i] * rRates[i];
                grandRev += sum;
                if (mIdx >= 0)
                {
                    grid[mIdx, col]++;
                    rev[mIdx] += sum;
                }
            }

            Console.WriteLine($"{"Модель",-22} | {"Пн",2} {"Вт",2} {"Ср",2} {"Чт",2} {"Пт",2} {"Сб",2} {"Нд",2} | {"Сума, грн",10}");
            Console.WriteLine(new string('-', 62));
            for (int m = 0; m < mCount; m++)
            {
                Console.Write($"{Trunc(mNames[m], 22),-22} | ");
                for (int d = 0; d < 7; d++) Console.Write($"{grid[m, d],2} ");
                Console.WriteLine($"| {rev[m],10:F2}");
            }
            Console.WriteLine($"Загальний виторг: {grandRev:F2} грн");
        }

        private static void SaveData(
            string file,
            int[] mIds, string[] mNames, bool[] mActive, int mCount, int nextM,
            int[] rIds, int[] rMIds, string[] rClients, DateTime[] rDates, int[] rHours, double[] rRates, double[] rDep, bool[] rRet, string[] rNotes, int rCount, int nextR,
            int[] uIds, string[] uLogins, int[] uHashes, string[] uNames, string[] uRoles, bool[] uActive, int uCount, int nextU)
        {
            using (StreamWriter sw = new StreamWriter(file, false, Encoding.UTF8))
            {
                sw.WriteLine("BIKERENTAL_V1");
                sw.WriteLine($"{nextM}|{nextR}|{nextU}");
                sw.WriteLine(mCount);
                for (int i = 0; i < mCount; i++) sw.WriteLine($"{mIds[i]}|{mNames[i]}|{(mActive[i] ? 1 : 0)}");
                sw.WriteLine(rCount);
                for (int i = 0; i < rCount; i++) sw.WriteLine($"{rIds[i]}|{rMIds[i]}|{rClients[i]}|{rDates[i].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)}|{rHours[i]}|{rRates[i].ToString("F2", CultureInfo.InvariantCulture)}|{rDep[i].ToString("F2", CultureInfo.InvariantCulture)}|{(rRet[i] ? 1 : 0)}|{rNotes[i]}");
                sw.WriteLine(uCount);
                for (int i = 0; i < uCount; i++) sw.WriteLine($"{uIds[i]}|{uLogins[i]}|{uHashes[i]}|{uNames[i]}|{uRoles[i]}|{(uActive[i] ? 1 : 0)}");
            }
            Console.WriteLine($"Збережено у «{file}».");
        }

        private static void LoadData(
            string file,
            int[] mIds, string[] mNames, bool[] mActive, ref int mCount, ref int nextM, int mCap,
            int[] rIds, int[] rMIds, string[] rClients, DateTime[] rDates, int[] rHours, double[] rRates, double[] rDep, bool[] rRet, string[] rNotes, ref int rCount, ref int nextR, int rCap,
            int[] uIds, string[] uLogins, int[] uHashes, string[] uNames, string[] uRoles, bool[] uActive, ref int uCount, ref int nextU, int uCap, ref int curUser)
        {
            if (!File.Exists(file)) { Console.WriteLine("Файл не знайдено."); return; }
            string[] lines = File.ReadAllLines(file, Encoding.UTF8);
            if (lines.Length < 4 || lines[0].Trim() != "BIKERENTAL_V1") { Console.WriteLine("Невірний формат файлу."); return; }

            int pos = 1;
            string[] ids = lines[pos++].Split('|');
            if (ids.Length >= 3) { int.TryParse(ids[0], out nextM); int.TryParse(ids[1], out nextR); int.TryParse(ids[2], out nextU); }

            int mc = 0; int.TryParse(lines[pos++], out mc);
            mCount = 0;
            for (int k = 0; k < mc && pos < lines.Length; k++, pos++)
            {
                string[] p = lines[pos].Split('|');
                if (p.Length >= 3 && int.TryParse(p[0], out int id) && mCount < mCap)
                {
                    mIds[mCount] = id; mNames[mCount] = p[1]; mActive[mCount] = p[2] == "1"; mCount++;
                }
            }

            int rc = 0; if (pos < lines.Length) int.TryParse(lines[pos++], out rc);
            rCount = 0;
            for (int k = 0; k < rc && pos < lines.Length; k++, pos++)
            {
                string[] p = lines[pos].Split('|');
                if (p.Length >= 9 && int.TryParse(p[0], out int id) && int.TryParse(p[1], out int mid) && int.TryParse(p[4], out int hrs) && double.TryParse(p[5], NumberStyles.Float, CultureInfo.InvariantCulture, out double rt) && double.TryParse(p[6], NumberStyles.Float, CultureInfo.InvariantCulture, out double dp) && rCount < rCap)
                {
                    DateTime.TryParseExact(p[3], new[] { "dd.MM.yyyy HH:mm", "dd.MM.yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt);
                    rIds[rCount] = id; rMIds[rCount] = mid; rClients[rCount] = p[2]; rDates[rCount] = dt; rHours[rCount] = hrs; rRates[rCount] = rt; rDep[rCount] = dp; rRet[rCount] = p[7] == "1"; rNotes[rCount] = p[8]; rCount++;
                }
            }

            int uc = 0; if (pos < lines.Length) int.TryParse(lines[pos++], out uc);
            if (uc > 0)
            {
                uCount = 0;
                for (int k = 0; k < uc && pos < lines.Length; k++, pos++)
                {
                    string[] p = lines[pos].Split('|');
                    if (p.Length >= 6 && int.TryParse(p[0], out int id) && int.TryParse(p[2], out int h) && uCount < uCap)
                    {
                        uIds[uCount] = id; uLogins[uCount] = p[1]; uHashes[uCount] = h; uNames[uCount] = p[3]; uRoles[uCount] = p[4]; uActive[uCount] = p[5] == "1"; uCount++;
                    }
                }
                curUser = 0;
            }
            Console.WriteLine("Дані завантажено.");
        }

        private static void CsvMenu(
            bool isAdmin, string csvFile,
            int[] rIds, int[] rMIds, string[] rClients, DateTime[] rDates, int[] rHours, double[] rRates, double[] rDep, bool[] rRet, string[] rNotes, ref int rCount, ref int nextR, int rCap,
            int[] mIds, string[] mNames, bool[] mActive, ref int mCount, ref int nextM, int mCap)
        {
            Console.WriteLine("1 — експорт у CSV   2 — імпорт з CSV [адмін]");
            string s = ReadMenuChoice("Вибір: ");
            if (s == "1")
            {
                using (StreamWriter sw = new StreamWriter(csvFile, false, new UTF8Encoding(true)))
                {
                    sw.WriteLine("ID;Модель;Клієнт;Дата;Години;Тариф;Сума;Повернено");
                    for (int i = 0; i < rCount; i++)
                    {
                        string mn = GetModelName(mIds, mNames, mCount, rMIds[i]);
                        sw.WriteLine($"{rIds[i]};\"{mn}\";\"{rClients[i]}\";\"{rDates[i].ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture)}\";{rHours[i]};{rRates[i].ToString("F2", CultureInfo.InvariantCulture)};{(rHours[i] * rRates[i]).ToString("F2", CultureInfo.InvariantCulture)};{(rRet[i] ? "так" : "ні")}");
                    }
                }
                Console.WriteLine($"Експортовано у «{csvFile}».");
            }
            else if (s == "2")
            {
                if (!CheckAdmin(isAdmin)) return;
                if (!File.Exists(csvFile)) { Console.WriteLine("CSV не знайдено."); return; }
                string[] lines = File.ReadAllLines(csvFile, Encoding.UTF8);
                int okCnt = 0, badCnt = 0;
                for (int i = 0; i < lines.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lines[i]) || i == 0) continue;
                    if (rCount >= rCap) break;
                    string[] p = lines[i].Split(';');
                    if (p.Length < 8) { badCnt++; continue; }
                    string mName = p[1].Trim('"');
                    string client = p[2].Trim('"');
                    string dtStr = p[3].Trim('"');
                    if (DateTime.TryParseExact(dtStr, new[] { "dd.MM.yyyy HH:mm", "dd.MM.yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)
                        && int.TryParse(p[4], out int hrs) && hrs >= 1 && hrs <= 240
                        && double.TryParse(p[5].Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out double rt) && rt >= 10 && rt <= 5000
                        && client.Length >= 2)
                    {
                        int mid = mCount > 0 ? mIds[0] : 1;
                        for (int m = 0; m < mCount; m++) if (NormalizeLowerTrim(mNames[m]) == NormalizeLowerTrim(mName)) { mid = mIds[m]; break; }
                        int idx = rCount++;
                        rIds[idx] = nextR++;
                        rMIds[idx] = mid;
                        rClients[idx] = client;
                        rDates[idx] = dt;
                        rHours[idx] = hrs;
                        rRates[idx] = rt;
                        rDep[idx] = 0;
                        rRet[idx] = NormalizeLowerTrim(p[7].Trim('"')) == "так";
                        rNotes[idx] = "Імпорт CSV";
                        okCnt++;
                    }
                    else badCnt++;
                }
                Console.WriteLine($"Імпортовано: {okCnt}, пропущено битих: {badCnt}.");
            }
        }

        private static void EncodingExperiment()
        {
            string[] samples = { "Bicycle", "Велосипед", "🚲" };
            for (int s = 0; s < samples.Length; s++)
            {
                string txt = samples[s];
                Console.WriteLine($"Рядок: «{txt}» | char: {txt.Length} | байт UTF-8: {Encoding.UTF8.GetByteCount(txt)}");
                for (int i = 0; i < txt.Length; i++)
                {
                    Console.WriteLine($"  [{i}] '{txt[i]}' -> код {(int)txt[i]}");
                }
            }
        }

        private static void BoundaryTests(int rCount, int rCap, bool[] mActive, int mCount)
        {
            int act = 0;
            for (int i = 0; i < mCount; i++) if (mActive[i]) act++;
            Console.WriteLine("T1 Порожній список -> повідомлення без збою");
            Console.WriteLine($"T2 Активних моделей: {act} -> захист при додаванні");
            Console.WriteLine($"T3 Записів: {rCount}/{rCap} -> контроль ліміту");
            Console.WriteLine("T4 Нечисловий ввід -> повторний запит");
            Console.WriteLine("T5 Видалення з середини -> зсув масивів");
            Console.WriteLine("T6 Битий рядок у CSV -> пропуск без аварії");
            Console.WriteLine("T7 Невірний пароль / роль -> відмова у доступі");
        }

        private static int FindById(int[] ids, int count, int id)
        {
            for (int i = 0; i < count; i++) if (ids[i] == id) return i;
            return -1;
        }

        private static string GetModelName(int[] ids, string[] names, int count, int id)
        {
            int idx = FindById(ids, count, id);
            return idx >= 0 ? names[idx] : $"Модель #{id}";
        }

        private static int ReadActiveModel(int[] ids, string[] names, bool[] active, int count)
        {
            for (int i = 0; i < count; i++) Console.WriteLine($"{ids[i]} — {names[i]} ({(active[i] ? "активна" : "вимкнена")})");
            while (true)
            {
                int code = ReadInt("Код активної моделі: ", 1, int.MaxValue);
                int idx = FindById(ids, count, code);
                if (idx >= 0 && active[idx]) return ids[idx];
                Console.WriteLine("Оберіть активну модель.");
            }
        }

        private static string NormalizeLowerTrim(string s) => string.IsNullOrWhiteSpace(s) ? string.Empty : s.Trim().ToLowerInvariant();
        private static string Trunc(string s, int w) => string.IsNullOrEmpty(s) ? string.Empty : (s.Length <= w ? s : s.Substring(0, w - 1) + "…");
        private static string ReadMenuChoice(string p) { Console.Write(p); string r = Console.ReadLine(); return r == null ? string.Empty : r.Trim(); }
        private static void PauseScreen() { Console.Write("\nНатисніть Enter..."); Console.ReadLine(); }

        private static string ReadNonEmpty(string p, int min, int max)
        {
            while (true)
            {
                Console.Write(p);
                string s = (Console.ReadLine() ?? string.Empty).Trim();
                if (s.Length >= min && s.Length <= max) return s;
                Console.WriteLine($"Введіть {min}..{max} символів.");
            }
        }

        private static int ReadInt(string p, int min, int max)
        {
            while (true)
            {
                Console.Write(p);
                if (int.TryParse((Console.ReadLine() ?? "").Trim(), out int v) && v >= min && v <= max) return v;
                Console.WriteLine($"Введіть ціле число {min}..{max}.");
            }
        }

        private static double ReadDouble(string p, double min, double max)
        {
            while (true)
            {
                Console.Write(p);
                string raw = (Console.ReadLine() ?? "").Trim().Replace(',', '.');
                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) && v >= min && v <= max) return v;
                Console.WriteLine($"Введіть число {min:F2}..{max:F2}.");
            }
        }

        private static DateTime ReadDateNotFuture(string p)
        {
            while (true)
            {
                Console.Write(p);
                string raw = (Console.ReadLine() ?? "").Trim();
                if (DateTime.TryParseExact(raw, new[] { "dd.MM.yyyy HH:mm", "dd.MM.yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt) && dt <= DateTime.Now.AddMinutes(5))
                    return dt;
                Console.WriteLine("Формат dd.MM.yyyy або dd.MM.yyyy HH:mm (не майбутнє).");
            }
        }

        private static bool ReadTakNi(string p)
        {
            while (true)
            {
                string s = NormalizeLowerTrim(ReadNonEmpty(p, 1, 10));
                if (s == "так") return true;
                if (s == "ні") return false;
                Console.WriteLine("Введіть «так» або «ні».");
            }
        }

        private static void SeedInitialData(
            int[] mIds, string[] mNames, bool[] mActive, ref int mCount, ref int nextM,
            int[] rIds, int[] rMIds, string[] rClients, DateTime[] rDates, int[] rHours, double[] rRates, double[] rDep, bool[] rRet, string[] rNotes, ref int rCount, ref int nextR,
            int[] uIds, string[] uLogins, int[] uHashes, string[] uNames, string[] uRoles, bool[] uActive, ref int uCount, ref int nextU)
        {
            EnsureFirstAdmin(uIds, uLogins, uHashes, uNames, uRoles, uActive, ref uCount, ref nextU);
            if (uCount < UserCapacity)
            {
                int i = uCount++;
                uIds[i] = nextU++; uLogins[i] = "petrenko"; uHashes[i] = PasswordHash("user1234");
                uNames[i] = "Петренко Марія"; uRoles[i] = "користувач"; uActive[i] = true;
            }
            string[] models = { "Гірський MTB 29", "Міський комфорт", "Електровелосипед City", "Шосейний Aero" };
            for (int i = 0; i < models.Length && mCount < ModelCapacity; i++)
            {
                int idx = mCount++;
                mIds[idx] = nextM++; mNames[idx] = models[i]; mActive[idx] = true;
            }
            DateTime now = DateTime.Now;
            AddSeed(rIds, rMIds, rClients, rDates, rHours, rRates, rDep, rRet, rNotes, ref rCount, ref nextR, mIds[0], "Іваненко Тарас", now.AddDays(-2), 3, 120, 1000, true, "Ок");
            AddSeed(rIds, rMIds, rClients, rDates, rHours, rRates, rDep, rRet, rNotes, ref rCount, ref nextR, mIds[1], "Савченко Олена", now.AddDays(-1), 2, 90, 500, true, "Ок");
            AddSeed(rIds, rMIds, rClients, rDates, rHours, rRates, rDep, rRet, rNotes, ref rCount, ref nextR, mIds[2], "Мельник Андрій", now.AddHours(-4), 4, 220, 2000, false, "У парку");
        }

        private static void AddSeed(
            int[] ids, int[] mIds, string[] clients, DateTime[] dates, int[] hours, double[] rates, double[] dep, bool[] ret, string[] notes,
            ref int count, ref int nextId, int mId, string client, DateTime dt, int hrs, double rt, double dp, bool r, string n)
        {
            if (count >= RentalCapacity) return;
            int idx = count++;
            ids[idx] = nextId++; mIds[idx] = mId; clients[idx] = client; dates[idx] = dt;
            hours[idx] = hrs; rates[idx] = rt; dep[idx] = dp; ret[idx] = r; notes[idx] = n;
        }
    }
}
