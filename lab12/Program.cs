using System;
using System.Globalization;

namespace BikeRental
{
    class Program
    {
        // ---------- Видачі (головна сутність) ----------
        const int Capacity = 100;
        static int[] rentIds = new int[Capacity];
        static int[] rentModelIds = new int[Capacity];      // код моделі з довідника
        static string[] rentClients = new string[Capacity];
        static DateTime[] rentDates = new DateTime[Capacity];
        static int[] rentHours = new int[Capacity];
        static double[] rentTariffs = new double[Capacity];  // грн за годину
        static double[] rentDeposits = new double[Capacity];
        static bool[] rentReturned = new bool[Capacity];
        static int rentCount = 0;
        static int nextRentId = 1;

        // ---------- Довідник моделей велосипедів (друга сутність) ----------
        const int CatCapacity = 20;
        static int[] catIds = new int[CatCapacity];
        static string[] catNames = new string[CatCapacity];
        static bool[] catActive = new bool[CatCapacity];
        static int catCount = 0;
        static int nextCatId = 1;


        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.InputEncoding = System.Text.Encoding.UTF8;

            bool running = true;
            while (running)
            {
                PrintMenu();
                int choice = ReadInt("Ваш вибір: ", 0, 8);
                switch (choice)
                {
                    case 1:
                        AddRental();
                        break;
                    case 2:
                        PrintRentals();
                        break;
                    case 3:
                        SearchRentals();
                        break;
                    case 4:
                        EditRental();
                        break;
                    case 5:
                        DeleteRental();
                        break;
                    case 6:
                        ShowPivot();
                        break;
                    case 7:
                        ModelsMenu();
                        break;
                    case 8:
                        SeedDemo();
                        break;
                    case 0:
                        running = false;
                        break;
                }
            }
        }

        static void PrintMenu()
        {
            Console.WriteLine();
            Console.WriteLine("=== Прокат велосипедів ===");
            Console.WriteLine("1. Додати видачу");
            Console.WriteLine("2. Переглянути всі видачі");
            Console.WriteLine("3. Пошук за клієнтом");
            Console.WriteLine("4. Змінити видачу");
            Console.WriteLine("5. Видалити видачу");
            Console.WriteLine("6. Зведена таблиця: моделі × місяці");
            Console.WriteLine("7. Довідник моделей велосипедів");
            Console.WriteLine("8. Заповнити демо-даними");
            Console.WriteLine("0. Вихід");
        }

        // ---------- Введення з перевіркою ----------
        static string ReadLineSafe()
        {
            string s = Console.ReadLine();
            if (s == null)
            {
                Environment.Exit(0); // кінець вводу
            }
            return s.Trim();
        }

        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = ReadLineSafe();
                if (s.Length > 0) return s;
                Console.WriteLine("Поле не може бути порожнім.");
            }
        }

        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = ReadLineSafe();
                int value;
                if (int.TryParse(s, out value) && value >= min && value <= max) return value;
                Console.WriteLine($"Введіть ціле число від {min} до {max}.");
            }
        }

        static double ReadDouble(string prompt, double min)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = ReadLineSafe().Replace(',', '.');
                double value;
                if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= min)
                    return value;
                Console.WriteLine($"Введіть число не менше {min}.");
            }
        }

        // Порожній ввід (Enter) — поточні дата й час.
        static DateTime ReadDate(string prompt)
        {
            string[] formats = { "dd.MM.yyyy HH:mm", "dd.MM.yyyy" };
            while (true)
            {
                Console.Write(prompt);
                string s = ReadLineSafe();
                if (s.Length == 0) return DateTime.Now;
                DateTime value;
                if (DateTime.TryParseExact(s, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
                    return value;
                Console.WriteLine("Формат: дд.мм.рррр гг:хх (або Enter — зараз).");
            }
        }

        static bool ReadYesNo(string prompt)
        {
            while (true)
            {
                Console.Write(prompt + " (т/н): ");
                string s = ReadLineSafe().ToLower();
                if (s == "т" || s == "так" || s == "y") return true;
                if (s == "н" || s == "ні" || s == "n") return false;
                Console.WriteLine("Введіть «т» або «н».");
            }
        }

        static string Trunc(string s, int n)
        {
            if (s.Length <= n) return s;
            return s.Substring(0, n - 1) + "…";
        }

        // ---------- CRUD над видачами ----------
        static int FindRentalIndex(int id)
        {
            for (int i = 0; i < rentCount; i++)
            {
                if (rentIds[i] == id) return i;
            }
            return -1;
        }

        static void AddRental()
        {
            if (rentCount == Capacity)
            {
                Console.WriteLine("Сховище видач заповнене.");
                return;
            }

            int modelId = ChooseModel();
            if (modelId < 0) return;
            string client = ReadText("Клієнт (ПІБ): ");
            DateTime date = ReadDate("Дата й час видачі (Enter — зараз): ");
            int hours = ReadInt("Кількість годин (1-720): ", 1, 720);
            double tariff = ReadDouble("Тариф за годину, грн: ", 0.01);
            double deposit = ReadDouble("Застава, грн: ", 0);

            rentIds[rentCount] = nextRentId;
            rentModelIds[rentCount] = modelId;
            rentClients[rentCount] = client;
            rentDates[rentCount] = date;
            rentHours[rentCount] = hours;
            rentTariffs[rentCount] = tariff;
            rentDeposits[rentCount] = deposit;
            rentReturned[rentCount] = false;
            rentCount++;
            nextRentId++;

            Console.WriteLine($"Видачу №{nextRentId - 1} додано.");
        }

        static void PrintRentalHeader()
        {
            Console.WriteLine($"{"№",4} {"Модель",-18} {"Клієнт",-16} {"Дата й час",-16} {"Год",4} {"Тариф",8} {"Застава",8} {"Повернено",-9}");
        }

        static void PrintRentalRow(int i)
        {
            string returned = rentReturned[i] ? "так" : "ні";
            string model = ModelName(rentModelIds[i]);
            Console.WriteLine($"{rentIds[i],4} {Trunc(model, 18),-18} {Trunc(rentClients[i], 16),-16} {rentDates[i]:dd.MM.yyyy HH:mm} {rentHours[i],4} {rentTariffs[i],8:F2} {rentDeposits[i],8:F2} {returned,-9}");
        }

        static void PrintRentals()
        {
            if (rentCount == 0)
            {
                Console.WriteLine("Видач ще немає.");
                return;
            }
            PrintRentalHeader();
            for (int i = 0; i < rentCount; i++)
            {
                PrintRentalRow(i);
            }
        }

        static void SearchRentals()
        {
            if (rentCount == 0)
            {
                Console.WriteLine("Видач ще немає.");
                return;
            }
            string query = ReadText("Частина імені клієнта: ").ToLower();
            int found = 0;
            for (int i = 0; i < rentCount; i++)
            {
                if (rentClients[i].ToLower().Contains(query))
                {
                    if (found == 0) PrintRentalHeader();
                    PrintRentalRow(i);
                    found++;
                }
            }
            if (found == 0) Console.WriteLine("Нічого не знайдено.");
        }

        static void EditRental()
        {
            if (rentCount == 0)
            {
                Console.WriteLine("Видач ще немає.");
                return;
            }
            int id = ReadInt("Номер видачі: ", 1, int.MaxValue);
            int i = FindRentalIndex(id);
            if (i < 0)
            {
                Console.WriteLine("Такої видачі немає.");
                return;
            }
            PrintRentalHeader();
            PrintRentalRow(i);

            Console.WriteLine("Що змінити: 1 — клієнт, 2 — години, 3 — тариф, 4 — застава, 5 — відмітка про повернення, 0 — скасувати");
            int field = ReadInt("Вибір: ", 0, 5);
            switch (field)
            {
                case 1:
                    rentClients[i] = ReadText("Новий клієнт: ");
                    break;
                case 2:
                    rentHours[i] = ReadInt("Нова кількість годин (1-720): ", 1, 720);
                    break;
                case 3:
                    rentTariffs[i] = ReadDouble("Новий тариф, грн: ", 0.01);
                    break;
                case 4:
                    rentDeposits[i] = ReadDouble("Нова застава, грн: ", 0);
                    break;
                case 5:
                    rentReturned[i] = ReadYesNo("Велосипед повернено?");
                    break;
                default:
                    return;
            }
            Console.WriteLine("Збережено.");
        }

        static void DeleteRental()
        {
            if (rentCount == 0)
            {
                Console.WriteLine("Видач ще немає.");
                return;
            }
            int id = ReadInt("Номер видачі для видалення: ", 1, int.MaxValue);
            int pos = FindRentalIndex(id);
            if (pos < 0)
            {
                Console.WriteLine("Такої видачі немає.");
                return;
            }
            if (!ReadYesNo("Видалити видачу №" + id + "?")) return;

            // зсуваємо хвіст масивів на одну позицію вліво
            for (int i = pos; i < rentCount - 1; i++)
            {
                rentIds[i] = rentIds[i + 1];
                rentModelIds[i] = rentModelIds[i + 1];
                rentClients[i] = rentClients[i + 1];
                rentDates[i] = rentDates[i + 1];
                rentHours[i] = rentHours[i + 1];
                rentTariffs[i] = rentTariffs[i + 1];
                rentDeposits[i] = rentDeposits[i + 1];
                rentReturned[i] = rentReturned[i + 1];
            }
            rentCount--;
            Console.WriteLine("Видалено.");
        }

        // ---------- Довідник моделей ----------
        static int CategoryIndex(int id)
        {
            for (int i = 0; i < catCount; i++)
            {
                if (catIds[i] == id) return i;
            }
            return -1;
        }

        // Код -> назва. Невідомий код не валить програму.
        static string ModelName(int id)
        {
            int i = CategoryIndex(id);
            if (i < 0) return "(невідома)";
            return catNames[i];
        }

        static void ModelsMenu()
        {
            bool back = false;
            while (!back)
            {
                Console.WriteLine();
                Console.WriteLine("--- Довідник моделей ---");
                Console.WriteLine("1. Додати модель");
                Console.WriteLine("2. Переглянути всі моделі");
                Console.WriteLine("3. Вимкнути / увімкнути модель");
                Console.WriteLine("0. Назад");
                int choice = ReadInt("Вибір: ", 0, 3);
                switch (choice)
                {
                    case 1:
                        AddModel();
                        break;
                    case 2:
                        PrintModels();
                        break;
                    case 3:
                        ToggleModel();
                        break;
                    case 0:
                        back = true;
                        break;
                }
            }
        }

        static void AddModel()
        {
            if (catCount == CatCapacity)
            {
                Console.WriteLine("Довідник заповнений.");
                return;
            }

            string name = ReadText("Назва моделі: ");
            for (int i = 0; i < catCount; i++)
            {
                if (catNames[i].ToLower() == name.ToLower())
                {
                    Console.WriteLine("Така модель вже є.");
                    return;
                }
            }

            catIds[catCount] = nextCatId;
            catNames[catCount] = name;
            catActive[catCount] = true;
            catCount++;
            nextCatId++;
            Console.WriteLine($"Модель «{name}» додано, код {nextCatId - 1}.");
        }

        static void PrintModels()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }
            Console.WriteLine($"{"Код",4} {"Назва",-24} {"Статус",-10}");
            for (int i = 0; i < catCount; i++)
            {
                string status = catActive[i] ? "активна" : "вимкнена";
                Console.WriteLine($"{catIds[i],4} {Trunc(catNames[i], 24),-24} {status,-10}");
            }
        }

        // Позицію не видаляємо, а вимикаємо: старі видачі зберігають назву.
        static void ToggleModel()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній.");
                return;
            }
            PrintModels();
            int id = ReadInt("Код моделі: ", 1, int.MaxValue);
            int i = CategoryIndex(id);
            if (i < 0)
            {
                Console.WriteLine("Такої моделі немає.");
                return;
            }
            catActive[i] = !catActive[i];
            Console.WriteLine(catActive[i] ? "Модель увімкнено." : "Модель вимкнено (у старих видачах назва лишається).");
        }

        // Показує лише активні моделі й повертає код обраної (або -1, якщо скасовано).
        static int ChooseModel()
        {
            int activeCount = 0;
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i]) activeCount++;
            }
            if (activeCount == 0)
            {
                Console.WriteLine("Немає активних моделей. Спершу додайте модель у довіднику (пункт 7).");
                return -1;
            }

            Console.WriteLine("Доступні моделі:");
            for (int i = 0; i < catCount; i++)
            {
                if (catActive[i]) Console.WriteLine($"  {catIds[i],3}. {catNames[i]}");
            }

            while (true)
            {
                int id = ReadInt("Код моделі (0 — скасувати): ", 0, int.MaxValue);
                if (id == 0) return -1;
                int idx = CategoryIndex(id);
                if (idx >= 0 && catActive[idx]) return id;
                Console.WriteLine("Такої активної моделі немає.");
            }
        }

        // ---------- Зведена таблиця ----------
        static string[] monthNames = { "Січ", "Лют", "Бер", "Кві", "Тра", "Чер", "Лип", "Сер", "Вер", "Жов", "Лис", "Гру" };

        // Рахує сітку: рядки — моделі з довідника, стовпці — місяці видачі.
        // byRevenue == false: у комірці кількість видач; true: виторг (години × тариф).
        // year == 0 — усі роки. Нічого не виводить.
        static double[,] BuildGrid(bool byRevenue, int year)
        {
            double[,] grid = new double[catCount, 12];

            for (int k = 0; k < rentCount; k++)
            {
                if (year != 0 && rentDates[k].Year != year) continue;

                int row = CategoryIndex(rentModelIds[k]);
                int col = rentDates[k].Month - 1; // місяць 1..12 -> індекс 0..11

                if (row >= 0 && col >= 0)
                {
                    if (byRevenue)
                    {
                        grid[row, col] += rentHours[k] * rentTariffs[k];
                    }
                    else
                    {
                        grid[row, col] += 1;
                    }
                }
            }
            return grid;
        }

        static void PrintGrid(double[,] grid, bool byRevenue)
        {
            int rows = grid.GetLength(0);
            int cols = grid.GetLength(1);
            string format = byRevenue ? "F2" : "F0";
            int w = byRevenue ? 10 : 5;

            Console.Write("Модель".PadRight(18));
            for (int j = 0; j < cols; j++)
            {
                Console.Write(monthNames[j].PadLeft(w));
            }
            Console.Write("Разом".PadLeft(w + 3));
            Console.WriteLine();

            double[] colTotals = new double[cols]; // накопичуються через усю таблицю
            double grandTotal = 0;

            for (int i = 0; i < rows; i++)
            {
                double rowTotal = 0; // свій для кожного рядка
                Console.Write(Trunc(catNames[i], 17).PadRight(18));
                for (int j = 0; j < cols; j++)
                {
                    Console.Write(grid[i, j].ToString(format).PadLeft(w));
                    rowTotal += grid[i, j];
                    colTotals[j] += grid[i, j];
                }
                Console.Write(rowTotal.ToString(format).PadLeft(w + 3));
                Console.WriteLine(); // після внутрішнього циклу
                grandTotal += rowTotal;
            }

            // нижній рядок із підсумками стовпців і загальний підсумок у куті
            double sumOfColTotals = 0;
            Console.Write("Разом".PadRight(18));
            for (int j = 0; j < cols; j++)
            {
                Console.Write(colTotals[j].ToString(format).PadLeft(w));
                sumOfColTotals += colTotals[j];
            }
            Console.Write(grandTotal.ToString(format).PadLeft(w + 3));
            Console.WriteLine();

            // Перевірка: сума підсумків рядків має дорівнювати сумі підсумків стовпців.
            bool ok = Math.Abs(grandTotal - sumOfColTotals) < 0.005;
            Console.WriteLine($"Перевірка: сума підсумків рядків = {grandTotal.ToString(format)}, " +
                              $"сума підсумків стовпців = {sumOfColTotals.ToString(format)} — " +
                              (ok ? "збіглися." : "НЕ збіглися, помилка в обході!"));
        }

        // Незалежний підрахунок для звірки: кількість видач і виторг (без застави — її повертають).
        static void SumRentals(int year, out int count, out double revenue)
        {
            count = 0;
            revenue = 0;
            for (int k = 0; k < rentCount; k++)
            {
                if (year != 0 && rentDates[k].Year != year) continue;
                count++;
                revenue += rentHours[k] * rentTariffs[k];
            }
        }

        static void ShowPivot()
        {
            if (catCount == 0)
            {
                Console.WriteLine("Довідник порожній — немає рядків для таблиці.");
                return;
            }
            if (rentCount == 0)
            {
                Console.WriteLine("Видач ще немає — таблиця буде порожньою.");
            }
            bool byRevenue = false;
            int year = 0;
            bool back = false;
            while (!back)
            {
                Console.WriteLine();
                string mode = byRevenue ? "виторг, грн" : "кількість видач";
                string yearText = year == 0 ? "усі" : year.ToString();
                Console.WriteLine($"Режим: {mode}; рік: {yearText}");

                // один метод будує обидва режими
                double[,] grid = BuildGrid(byRevenue, year);
                PrintGrid(grid, byRevenue);

                int totalCount;
                double totalRevenue;
                SumRentals(year, out totalCount, out totalRevenue);
                Console.WriteLine($"Усього видач: {totalCount}; загальний виторг: {totalRevenue:F2} грн");

                Console.WriteLine("1 — перемкнути режим, 2 — змінити рік, 0 — назад");
                int choice = ReadInt("Вибір: ", 0, 2);
                if (choice == 1) byRevenue = !byRevenue;
                else if (choice == 2) year = ReadInt("Рік (0 — усі): ", 0, 9999);
                else back = true;
            }
        }

        // Демо-дані для перевірки й звіту (тільки в порожню програму).
        static void SeedDemo()
        {
            if (catCount > 0 || rentCount > 0)
            {
                Console.WriteLine("Демо-дані додаються лише в порожню програму.");
                return;
            }
            string[] models = { "Гірський MTB", "Міський", "Електровелосипед", "Дитячий", "Шосейний" };
            for (int i = 0; i < models.Length; i++)
            {
                catIds[catCount] = nextCatId;
                catNames[catCount] = models[i];
                catActive[catCount] = true;
                catCount++;
                nextCatId++;
            }

            string[] clients = { "Іваненко Олег", "Петренко Анна", "Коваль Ігор", "Шевчук Марія" };
            int[] modelIds = { 1, 2, 3, 1, 4, 2, 5, 3, 1, 2 };
            int[] months = { 3, 5, 5, 7, 7, 7, 9, 9, 11, 11 };
            int[] hours = { 2, 3, 4, 5, 1, 2, 6, 3, 2, 4 };
            double[] tariffs = { 80, 50, 150, 80, 40, 50, 120, 150, 80, 50 };

            for (int k = 0; k < modelIds.Length; k++)
            {
                rentIds[rentCount] = nextRentId;
                rentModelIds[rentCount] = modelIds[k];
                rentClients[rentCount] = clients[k % clients.Length];
                rentDates[rentCount] = new DateTime(2026, months[k], 10 + k, 12, 0, 0);
                rentHours[rentCount] = hours[k];
                rentTariffs[rentCount] = tariffs[k];
                rentDeposits[rentCount] = 500;
                rentReturned[rentCount] = k % 3 != 0;
                rentCount++;
                nextRentId++;
            }
            Console.WriteLine("Додано 5 моделей і 10 видач.");
        }

    }
}
