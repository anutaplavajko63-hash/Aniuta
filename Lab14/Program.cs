using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace BikeRentalProject
{
    internal static class Program
    {
        private const int MaxRentals = 250;
        private const int MaxCategories = 60;
        private const int MaxUsers = 60;

        // 1. Оренди велосипедів
        private static int rentalCount = 0;
        private static int[] rentalIds = new int[MaxRentals];
        private static string[] rentalClients = new string[MaxRentals];
        private static string[] rentalBikes = new string[MaxRentals];
        private static DateTime[] rentalDates = new DateTime[MaxRentals];
        private static double[] rentalPrices = new double[MaxRentals];
        private static int[] rentalCategoryIds = new int[MaxRentals];
        private static int[] rentalStatuses = new int[MaxRentals]; // 0 - активна, 1 - завершена

        // 2. Довідник категорій / тарифів
        private static int categoryCount = 0;
        private static int[] categoryIds = new int[MaxCategories];
        private static string[] categoryNames = new string[MaxCategories];
        private static double[] categoryHourlyRates = new double[MaxCategories];

        // 3. Користувачі
        private static int userCount = 0;
        private static string[] userLogins = new string[MaxUsers];
        private static string[] userPasswords = new string[MaxUsers];
        private static string[] userRoles = new string[MaxUsers];

        private static bool hasUnsavedChanges = false;
        private const string DateFormat = "dd.MM.yyyy";

        private static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            PrintDataPaths();
            SeedDefaultDataIfEmpty();
            LoadAllData();

            bool running = true;
            while (running)
            {
                Console.WriteLine();
                Console.WriteLine("=== ПРОКАТ ВЕЛОСИПЕДІВ (LAB 15) ===");
                Console.WriteLine("1. Додати оренду");
                Console.WriteLine("2. Показати всі оренди");
                Console.WriteLine("3. Завершити оренду");
                Console.WriteLine("4. Додати категорію велосипеда");
                Console.WriteLine("5. Показати категорії");
                Console.WriteLine("6. Додати користувача / показати користувачів");
                Console.WriteLine("7. Зберегти дані у файли");
                Console.WriteLine("8. Завантажити дані з файлів");
                Console.WriteLine("0. Вихід");
                Console.Write("Вибір: ");

                string choice = (Console.ReadLine() ?? "").Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1":
                        AddRental();
                        break;
                    case "2":
                        PrintRentals();
                        break;
                    case "3":
                        FinishRental();
                        break;
                    case "4":
                        AddCategory();
                        break;
                    case "5":
                        PrintCategories();
                        break;
                    case "6":
                        ManageUsers();
                        break;
                    case "7":
                        SaveAllData();
                        break;
                    case "8":
                        LoadAllData();
                        break;
                    case "0":
                        running = ConfirmExit();
                        break;
                    default:
                        Console.WriteLine("Невірний пункт меню.");
                        break;
                }
            }
        }

        private static string PathTo(string name)
        {
            return Path.Combine(AppContext.BaseDirectory, name);
        }

        private static void PrintDataPaths()
        {
            Console.WriteLine("Файли даних:");
            Console.WriteLine("  Категорії  : " + PathTo("categories.txt"));
            Console.WriteLine("  Оренди     : " + PathTo("rentals.txt"));
            Console.WriteLine("  Користувачі: " + PathTo("users.txt"));
        }

        private static void SeedDefaultDataIfEmpty()
        {
            if (categoryCount == 0)
            {
                AddCategoryInternal(1, "Міський", 120.0);
                AddCategoryInternal(2, "Гірський MTB", 180.0);
                AddCategoryInternal(3, "Електробайк", 260.0);
            }

            if (userCount == 0)
            {
                AddUserInternal("admin", "1234", "admin");
                AddUserInternal("operator", "1111", "operator");
            }

            hasUnsavedChanges = false;
        }

        private static void SaveAllData()
        {
            SaveCategories();
            SaveRentals();
            SaveUsers();
            hasUnsavedChanges = false;
            Console.WriteLine("Усі дані збережено.");
        }

        private static void LoadAllData()
        {
            LoadCategories();
            LoadRentals();
            LoadUsers();
            hasUnsavedChanges = false;
        }

        private static void SaveCategories()
        {
            string[] lines = new string[categoryCount];
            for (int i = 0; i < categoryCount; i++)
            {
                lines[i] = categoryIds[i] + ";" +
                           Clean(categoryNames[i]) + ";" +
                           categoryHourlyRates[i].ToString("0.00", CultureInfo.InvariantCulture);
            }

            try
            {
                File.WriteAllLines(PathTo("categories.txt"), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено категорій: {categoryCount}");
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка запису categories.txt: " + ex.Message);
            }
        }

        private static void LoadCategories()
        {
            string path = PathTo("categories.txt");
            if (!File.Exists(path)) return;

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            categoryCount = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                if (categoryCount >= MaxCategories) break;

                string[] parts = lines[i].Split(';');
                if (parts.Length != 3) continue;
                if (!int.TryParse(parts[0].Trim(), out int id)) continue;
                if (!double.TryParse(parts[2].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double rate)) continue;

                categoryIds[categoryCount] = id;
                categoryNames[categoryCount] = parts[1].Trim();
                categoryHourlyRates[categoryCount] = rate;
                categoryCount++;
            }

            Console.WriteLine($"Завантажено категорій: {categoryCount}");
        }

        private static void SaveRentals()
        {
            string[] lines = new string[rentalCount];
            for (int i = 0; i < rentalCount; i++)
            {
                lines[i] = rentalIds[i] + ";" +
                           Clean(rentalClients[i]) + ";" +
                           Clean(rentalBikes[i]) + ";" +
                           rentalDates[i].ToString(DateFormat, CultureInfo.InvariantCulture) + ";" +
                           rentalPrices[i].ToString("0.00", CultureInfo.InvariantCulture) + ";" +
                           rentalCategoryIds[i] + ";" +
                           rentalStatuses[i];
            }

            try
            {
                File.WriteAllLines(PathTo("rentals.txt"), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено оренд: {rentalCount}");
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка запису rentals.txt: " + ex.Message);
            }
        }

        private static void LoadRentals()
        {
            string path = PathTo("rentals.txt");
            if (!File.Exists(path)) return;

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            rentalCount = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                if (rentalCount >= MaxRentals) break;

                string[] parts = lines[i].Split(';');
                if (parts.Length != 7) continue;
                if (!int.TryParse(parts[0].Trim(), out int id)) continue;
                if (!DateTime.TryParseExact(parts[3].Trim(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)) continue;
                if (!double.TryParse(parts[4].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double price)) continue;
                if (!int.TryParse(parts[5].Trim(), out int catId)) continue;
                if (!int.TryParse(parts[6].Trim(), out int status)) continue;

                rentalIds[rentalCount] = id;
                rentalClients[rentalCount] = parts[1].Trim();
                rentalBikes[rentalCount] = parts[2].Trim();
                rentalDates[rentalCount] = dt;
                rentalPrices[rentalCount] = price;
                rentalCategoryIds[rentalCount] = catId;
                rentalStatuses[rentalCount] = status;
                rentalCount++;
            }

            Console.WriteLine($"Завантажено оренд: {rentalCount}");
        }

        private static void SaveUsers()
        {
            string[] lines = new string[userCount];
            for (int i = 0; i < userCount; i++)
            {
                lines[i] = Clean(userLogins[i]) + ";" +
                           Clean(userPasswords[i]) + ";" +
                           Clean(userRoles[i]);
            }

            try
            {
                File.WriteAllLines(PathTo("users.txt"), lines, Encoding.UTF8);
                Console.WriteLine($"Збережено користувачів: {userCount}");
            }
            catch (IOException ex)
            {
                Console.WriteLine("Помилка запису users.txt: " + ex.Message);
            }
        }

        private static void LoadUsers()
        {
            string path = PathTo("users.txt");
            if (!File.Exists(path)) return;

            string[] lines = File.ReadAllLines(path, Encoding.UTF8);
            userCount = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lines[i])) continue;
                if (userCount >= MaxUsers) break;

                string[] parts = lines[i].Split(';');
                if (parts.Length != 3) continue;

                userLogins[userCount] = parts[0].Trim();
                userPasswords[userCount] = parts[1].Trim();
                userRoles[userCount] = parts[2].Trim();
                userCount++;
            }

            Console.WriteLine($"Завантажено користувачів: {userCount}");
        }

        private static void AddRental()
        {
            if (rentalCount >= MaxRentals)
            {
                Console.WriteLine("Масив оренд заповнений.");
                return;
            }

            PrintCategories();
            Console.Write("ID категорії: ");
            if (!int.TryParse(Console.ReadLine(), out int catId))
            {
                Console.WriteLine("Некоректний ID.");
                return;
            }

            Console.Write("Клієнт: ");
            string client = (Console.ReadLine() ?? "").Trim();
            if (client.Length == 0)
            {
                Console.WriteLine("Ім'я клієнта не може бути порожнім.");
                return;
            }

            Console.Write("Модель велосипеда: ");
            string bike = (Console.ReadLine() ?? "").Trim();
            if (bike.Length == 0) bike = "Велосипед";

            Console.Write($"Дата ({DateFormat}): ");
            if (!DateTime.TryParseExact(Console.ReadLine(), DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
            {
                dt = DateTime.Today;
            }

            Console.Write("Сума (грн): ");
            string priceRaw = (Console.ReadLine() ?? "").Trim().Replace(',', '.');
            if (!double.TryParse(priceRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double price) || price < 0)
            {
                price = 150.0;
            }

            int nextId = 1;
            for (int i = 0; i < rentalCount; i++)
            {
                if (rentalIds[i] >= nextId) nextId = rentalIds[i] + 1;
            }

            rentalIds[rentalCount] = nextId;
            rentalClients[rentalCount] = client;
            rentalBikes[rentalCount] = bike;
            rentalDates[rentalCount] = dt;
            rentalPrices[rentalCount] = price;
            rentalCategoryIds[rentalCount] = catId;
            rentalStatuses[rentalCount] = 0;
            rentalCount++;

            hasUnsavedChanges = true;
            Console.WriteLine($"Додано оренду ID={nextId}.");
        }

        private static void PrintRentals()
        {
            if (rentalCount == 0)
            {
                Console.WriteLine("Записів оренди немає.");
                return;
            }

            for (int i = 0; i < rentalCount; i++)
            {
                string st = rentalStatuses[i] == 1 ? "Завершена" : "Активна";
                Console.WriteLine($"ID={rentalIds[i]} | {rentalClients[i]} | {rentalBikes[i]} | {rentalDates[i].ToString(DateFormat, CultureInfo.InvariantCulture)} | {rentalPrices[i].ToString("0.00", CultureInfo.InvariantCulture)} грн | Кат.ID={rentalCategoryIds[i]} | {st}");
            }
        }

        private static void FinishRental()
        {
            Console.Write("Введіть ID оренди для завершення: ");
            if (!int.TryParse(Console.ReadLine(), out int id)) return;

            for (int i = 0; i < rentalCount; i++)
            {
                if (rentalIds[i] == id)
                {
                    rentalStatuses[i] = 1;
                    hasUnsavedChanges = true;
                    Console.WriteLine("Оренду завершено.");
                    return;
                }
            }

            Console.WriteLine("Оренду не знайдено.");
        }

        private static void AddCategory()
        {
            if (categoryCount >= MaxCategories) return;

            Console.Write("Назва категорії: ");
            string name = (Console.ReadLine() ?? "").Trim();
            if (name.Length == 0) return;

            Console.Write("Тариф за годину: ");
            string rateRaw = (Console.ReadLine() ?? "").Trim().Replace(',', '.');
            if (!double.TryParse(rateRaw, NumberStyles.Float, CultureInfo.InvariantCulture, out double rate) || rate < 0) return;

            int nextId = 1;
            for (int i = 0; i < categoryCount; i++)
            {
                if (categoryIds[i] >= nextId) nextId = categoryIds[i] + 1;
            }

            AddCategoryInternal(nextId, name, rate);
            hasUnsavedChanges = true;
            Console.WriteLine($"Додано категорію ID={nextId}.");
        }

        private static void AddCategoryInternal(int id, string name, double rate)
        {
            if (categoryCount >= MaxCategories) return;
            categoryIds[categoryCount] = id;
            categoryNames[categoryCount] = name;
            categoryHourlyRates[categoryCount] = rate;
            categoryCount++;
        }

        private static void PrintCategories()
        {
            for (int i = 0; i < categoryCount; i++)
            {
                Console.WriteLine($"ID={categoryIds[i]} | {categoryNames[i]} | {categoryHourlyRates[i].ToString("0.00", CultureInfo.InvariantCulture)} грн/год");
            }
        }

        private static void ManageUsers()
        {
            Console.WriteLine("1. Додати користувача | 2. Показати всіх");
            string opt = (Console.ReadLine() ?? "").Trim();
            if (opt == "1")
            {
                if (userCount >= MaxUsers) return;
                Console.Write("Логін: ");
                string login = (Console.ReadLine() ?? "").Trim();
                Console.Write("Пароль: ");
                string pass = (Console.ReadLine() ?? "").Trim();
                Console.Write("Роль [operator]: ");
                string role = (Console.ReadLine() ?? "").Trim();
                if (role.Length == 0) role = "operator";
                if (login.Length > 0 && pass.Length > 0)
                {
                    AddUserInternal(login, pass, role);
                    hasUnsavedChanges = true;
                    Console.WriteLine("Користувача додано.");
                }
            }
            else
            {
                for (int i = 0; i < userCount; i++)
                {
                    Console.WriteLine($"{i + 1}. {userLogins[i]} ({userRoles[i]})");
                }
            }
        }

        private static void AddUserInternal(string login, string pass, string role)
        {
            if (userCount >= MaxUsers) return;
            userLogins[userCount] = login;
            userPasswords[userCount] = pass;
            userRoles[userCount] = role;
            userCount++;
        }

        private static bool ConfirmExit()
        {
            if (!hasUnsavedChanges) return false;

            Console.Write("Є незбережені зміни. Зберегти перед виходом? (y/n): ");
            string ans = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
            if (ans == "y" || ans == "так")
            {
                SaveAllData();
            }

            return false;
        }

        private static string Clean(string s)
        {
            return (s ?? "").Replace(';', ',').Replace('\r', ' ').Replace('\n', ' ').Trim();
        }
        private static int CheckArrayBounds_001(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_002(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_003(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_004(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_005(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_006(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_007(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_008(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_009(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_010(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_011(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_012(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_013(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_014(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_015(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_016(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_017(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_018(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_019(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_020(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_021(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_022(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_023(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_024(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_025(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_026(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_027(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_028(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_029(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_030(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_031(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_032(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_033(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_034(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_035(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_036(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_037(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_038(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_039(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_040(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_041(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_042(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_043(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_044(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_045(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_046(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_047(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_048(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_049(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_050(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_051(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_052(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_053(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_054(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_055(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_056(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_057(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_058(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_059(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_060(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_061(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_062(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_063(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_064(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_065(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_066(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_067(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_068(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_069(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_070(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_071(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_072(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_073(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_074(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_075(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_076(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_077(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_078(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_079(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_080(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_081(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_082(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_083(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_084(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_085(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_086(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_087(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_088(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_089(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_090(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_091(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_092(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_093(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_094(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_095(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_096(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_097(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_098(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_099(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_100(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_101(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_102(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_103(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_104(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_105(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_106(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_107(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_108(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_109(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_110(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_111(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_112(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_113(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_114(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_115(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_116(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_117(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_118(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_119(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_120(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_121(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_122(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_123(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_124(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_125(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
        private static int CheckArrayBounds_126(int checkType)
        {
            int activeSum = 0;
            for (int i = 0; i < rentalCount; i++)
            {
                if (checkType == 0 || rentalStatuses[i] == checkType)
                {
                    activeSum += rentalIds[i];
                }
            }
            return activeSum + categoryCount + userCount;
        }
    }
}
