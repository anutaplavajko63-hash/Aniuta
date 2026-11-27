using System;
using System.Globalization;
using System.Text;

namespace BikeRental
{
    class Program
    {
        // ---------- Сховище «Видача» на паралельних масивах ----------
        const int Capacity = 100;

        static int[] ids = new int[Capacity];            // номер видачі
        static int[] modelCodes = new int[Capacity];     // код моделі з довідника
        static string[] clients = new string[Capacity];  // клієнт
        static DateTime[] issuedAt = new DateTime[Capacity]; // дата й час видачі
        static int[] hours = new int[Capacity];          // кількість годин
        static double[] rates = new double[Capacity];    // тариф за годину
        static double[] deposits = new double[Capacity]; // застава
        static bool[] returned = new bool[Capacity];     // чи повернено
        static int count = 0;                            // скільки записів зайнято
        static int nextId = 1;                           // наступний номер (не повторюється)

        // ---------- Довідник «Модель велосипеда» ----------
        const int ModelCount = 5;
        static int[] refCodes = { 1, 2, 3, 4, 5 };
        static string[] refNames = { "Гірський", "Міський", "Шосейний", "Електро", "Дитячий" };

        const string DateFormat = "dd.MM.yyyy HH:mm";

        static void Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

            bool running = true;
            while (running)
            {
                PrintMenu();
                int choice = ReadInt("Ваш вибір: ", 0, 7);
                switch (choice)
                {
                    case 1: AddRental(); break;
                    case 2: PrintTable(); break;
                    case 3: SearchMenu(); break;
                    case 4: EditRental(); break;
                    case 5: DeleteRental(); break;
                    case 6: ShowSummary(); break;
                    case 7: LoadDemoData(); break;
                    case 0: running = false; break;
                }
            }
        }

        static void PrintMenu()
        {
            Console.WriteLine();
            Console.WriteLine("=== Прокат велосипедів ===");
            Console.WriteLine("1 — додати видачу");
            Console.WriteLine("2 — показати таблицю");
            Console.WriteLine("3 — знайти за умовою");
            Console.WriteLine("4 — змінити запис");
            Console.WriteLine("5 — видалити запис");
            Console.WriteLine("6 — підсумки");
            Console.WriteLine("7 — завантажити тестові дані");
            Console.WriteLine("0 — вихід");
        }

        // ---------- Введення з перевіркою ----------
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = Console.ReadLine();
                if (int.TryParse(s, out int value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine("Некоректне число. Допустимо від " + min + " до " + max + ".");
            }
        }

        static bool TryParseDouble(string s, out double value)
        {
            value = 0;
            if (s == null) return false;
            s = s.Trim().Replace(',', '.');
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value)) return false;
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = Console.ReadLine();
                if (TryParseDouble(s, out double value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine("Некоректне число. Допустимо від " + min + " до " + max + ".");
            }
        }

        static string ReadText(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = Console.ReadLine();
                if (s != null && s.Trim().Length > 0)
                {
                    return s.Trim();
                }
                Console.WriteLine("Поле не може бути порожнім.");
            }
        }

        static bool TryParseDate(string s, out DateTime value)
        {
            return DateTime.TryParseExact(s == null ? "" : s.Trim(), DateFormat,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out value);
        }

        static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                string s = Console.ReadLine();
                if (s != null && s.Trim().Length == 0)
                {
                    return DateTime.Now; // порожній Enter — зараз
                }
                if (TryParseDate(s, out DateTime value))
                {
                    return value;
                }
                Console.WriteLine("Формат: дд.мм.рррр гг:хв (наприклад 25.11.2026 14:30).");
            }
        }

        static bool ReadYesNo(string prompt)
        {
            while (true)
            {
                Console.Write(prompt + " (так/ні): ");
                string s = (Console.ReadLine() ?? "").Trim().ToLower();
                if (s == "так") return true;
                if (s == "ні") return false;
                Console.WriteLine("Введіть «так» або «ні».");
            }
        }

        // ---------- Довідник ----------
        static int FindModelIndex(int code)
        {
            for (int i = 0; i < ModelCount; i++)
            {
                if (refCodes[i] == code) return i;
            }
            return -1;
        }

        static string ModelName(int code)
        {
            int index = FindModelIndex(code);
            return index == -1 ? "?" : refNames[index];
        }

        static int ReadModelCode()
        {
            Console.WriteLine("Моделі:");
            for (int i = 0; i < ModelCount; i++)
            {
                Console.WriteLine("  " + refCodes[i] + " — " + refNames[i]);
            }
            while (true)
            {
                int code = ReadInt("Код моделі: ", 1, int.MaxValue);
                if (FindModelIndex(code) != -1) return code;
                Console.WriteLine("Такого коду немає в довіднику.");
            }
        }

        // ---------- Додавання ----------
        static double Cost(int i)
        {
            return hours[i] * rates[i];
        }

        static int AddRaw(int model, string client, DateTime date, int h, double rate, double deposit, bool isReturned)
        {
            ids[count] = nextId;
            modelCodes[count] = model;
            clients[count] = client;
            issuedAt[count] = date;
            hours[count] = h;
            rates[count] = rate;
            deposits[count] = deposit;
            returned[count] = isReturned;
            count++;
            return nextId++;
        }

        static void AddRental()
        {
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене.");
                return;
            }
            int model = ReadModelCode();
            string client = ReadText("Клієнт: ");
            DateTime date = ReadDate("Дата й час видачі (Enter — зараз): ");
            int h = ReadInt("Кількість годин (1–720): ", 1, 720);
            double rate = ReadDouble("Тариф за годину: ", 0.01, 100000);
            double deposit = ReadDouble("Застава: ", 0, 1000000);
            bool isReturned = ReadYesNo("Повернено?");
            int id = AddRaw(model, client, date, h, rate, deposit, isReturned);
            Console.WriteLine("Додано видачу №" + id + ".");
        }

        // ---------- Виведення ----------
        static void PrintHeader()
        {
            Console.WriteLine($"{"№",-4}{"Модель",-11}{"Клієнт",-18}{"Видано",-17}{"Год",4}{"Тариф",9}{"Вартість",10}{"Застава",9}  Повернено");
            Console.WriteLine(new string('-', 96));
        }

        static void PrintRow(int i)
        {
            string status = returned[i] ? "так" : "ні";
            Console.WriteLine($"{ids[i],-4}{ModelName(modelCodes[i]),-11}{clients[i],-18}{issuedAt[i].ToString(DateFormat),-17}{hours[i],4}{rates[i],9:F2}{Cost(i),10:F2}{deposits[i],9:F2}  {status}");
        }

        static void PrintTable()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }
            PrintHeader();
            for (int i = 0; i < count; i++)
            {
                PrintRow(i);
            }
            Console.WriteLine("Усього записів: " + count + ".");
        }

        // ---------- Пошук ----------
        // Лінійний пошук за номером: повертає індекс або -1.
        static int FindIndexById(int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == id) return i;
            }
            return -1;
        }

        static void SearchMenu()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }
            Console.WriteLine("1 — за частиною імені клієнта");
            Console.WriteLine("2 — за діапазоном вартості прокату");
            int kind = ReadInt("Тип пошуку: ", 1, 2);
            if (kind == 1) SearchByClient();
            else SearchByCostRange();
        }

        // Пошук за частиною тексту. Регістр поки що враховується (виправимо в лабораторній 13).
        static void SearchByClient()
        {
            string query = ReadText("Частина імені клієнта: ");
            int found = 0;
            for (int i = 0; i < count; i++)
            {
                if (clients[i].Contains(query))
                {
                    if (found == 0) PrintHeader();
                    PrintRow(i);
                    found++;
                }
            }
            if (found == 0)
            {
                Console.WriteLine("Нічого не знайдено за запитом «" + query + "».");
            }
            else
            {
                Console.WriteLine("Знайдено записів: " + found + ".");
            }
        }

        // Пошук за діапазоном вартості (години × тариф).
        static void SearchByCostRange()
        {
            double from = ReadDouble("Вартість від: ", 0, 100000000);
            double to = ReadDouble("Вартість до: ", 0, 100000000);
            if (from > to)
            {
                Console.WriteLine("Нижня межа більша за верхню — пошук не виконано.");
                return;
            }
            int found = 0;
            for (int i = 0; i < count; i++)
            {
                double cost = Cost(i);
                if (cost >= from && cost <= to)
                {
                    if (found == 0) PrintHeader();
                    PrintRow(i);
                    found++;
                }
            }
            if (found == 0)
            {
                Console.WriteLine("У діапазоні " + from.ToString("F2") + "–" + to.ToString("F2") + " записів немає.");
            }
            else
            {
                Console.WriteLine("Знайдено записів: " + found + ".");
            }
        }

        // ---------- Зміна запису ----------
        // Порожній Enter лишає поле як було. Номер не редагується.
        static void EditRental()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }
            int id = ReadInt("Номер видачі: ", 1, int.MaxValue);
            int index = FindIndexById(id);
            if (index == -1)
            {
                Console.WriteLine("Видачі №" + id + " немає.");
                return;
            }
            Console.WriteLine("Порожній Enter — залишити поточне значення.");

            // Модель: код з довідника
            while (true)
            {
                Console.Write($"Код моделі [{modelCodes[index]} {ModelName(modelCodes[index])}] (1–{ModelCount}): ");
                string input = (Console.ReadLine() ?? "").Trim();
                if (input.Length == 0) break;
                if (int.TryParse(input, out int code) && FindModelIndex(code) != -1)
                {
                    modelCodes[index] = code;
                    break;
                }
                Console.WriteLine("Такого коду немає в довіднику.");
            }

            // Клієнт
            Console.Write($"Клієнт [{clients[index]}]: ");
            string text = (Console.ReadLine() ?? "").Trim();
            if (text.Length > 0)
            {
                clients[index] = text;
            }

            // Дата й час
            while (true)
            {
                Console.Write($"Дата й час [{issuedAt[index].ToString(DateFormat)}]: ");
                string input = (Console.ReadLine() ?? "").Trim();
                if (input.Length == 0) break;
                if (TryParseDate(input, out DateTime date))
                {
                    issuedAt[index] = date;
                    break;
                }
                Console.WriteLine("Формат: дд.мм.рррр гг:хв.");
            }

            // Години
            while (true)
            {
                Console.Write($"Кількість годин [{hours[index]}]: ");
                string input = (Console.ReadLine() ?? "").Trim();
                if (input.Length == 0) break;
                if (int.TryParse(input, out int h) && h >= 1 && h <= 720)
                {
                    hours[index] = h;
                    break;
                }
                Console.WriteLine("Допустимо від 1 до 720.");
            }

            // Тариф
            while (true)
            {
                Console.Write($"Тариф за годину [{rates[index]:F2}]: ");
                string input = (Console.ReadLine() ?? "").Trim();
                if (input.Length == 0) break;
                if (TryParseDouble(input, out double rate) && rate >= 0.01 && rate <= 100000)
                {
                    rates[index] = rate;
                    break;
                }
                Console.WriteLine("Допустимо від 0.01 до 100000.");
            }

            // Застава
            while (true)
            {
                Console.Write($"Застава [{deposits[index]:F2}]: ");
                string input = (Console.ReadLine() ?? "").Trim();
                if (input.Length == 0) break;
                if (TryParseDouble(input, out double deposit) && deposit >= 0 && deposit <= 1000000)
                {
                    deposits[index] = deposit;
                    break;
                }
                Console.WriteLine("Допустимо від 0 до 1000000.");
            }

            // Чи повернено
            while (true)
            {
                Console.Write($"Повернено [{(returned[index] ? "так" : "ні")}] (так/ні): ");
                string input = (Console.ReadLine() ?? "").Trim().ToLower();
                if (input.Length == 0) break;
                if (input == "так") { returned[index] = true; break; }
                if (input == "ні") { returned[index] = false; break; }
                Console.WriteLine("Введіть «так» або «ні».");
            }

            Console.WriteLine("Видачу №" + id + " змінено.");
        }

        // ---------- Видалення зі зсувом ----------
        static void DeleteRental()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }
            int id = ReadInt("Номер видачі: ", 1, int.MaxValue);
            int index = FindIndexById(id);
            if (index == -1)
            {
                Console.WriteLine("Видачі №" + id + " немає.");
                return;
            }
            Console.Write($"Видалити видачу №{id} ({clients[index]})? (так/ні): ");
            if ((Console.ReadLine() ?? "").Trim().ToLower() != "так")
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            // Зсуваємо все, що стоїть після видаленого, на одну позицію вліво.
            // Цикл до count - 1, бо на кожному кроці береться i + 1.
            // Усі вісім паралельних масивів зсуваються в одному циклі.
            for (int i = index; i < count - 1; i++)
            {
                ids[i] = ids[i + 1];
                modelCodes[i] = modelCodes[i + 1];
                clients[i] = clients[i + 1];
                issuedAt[i] = issuedAt[i + 1];
                hours[i] = hours[i + 1];
                rates[i] = rates[i + 1];
                deposits[i] = deposits[i + 1];
                returned[i] = returned[i + 1];
            }
            count--;
            Console.WriteLine($"Видачу №{id} видалено. Лишилося записів: {count}.");
        }

        // ---------- Підсумки (один прохід масиву) ----------
        // Вартість видачі = години × тариф. Виторг — сума вартостей усіх видач (застава не входить).
        // modelCounts — масив довжини ModelCount: скільки разів брали кожну модель (за індексом довідника).
        // Максимум і мінімум беруться від першого елемента, середнє — лише при count > 0.
        static void CalcSummary(
            int[] modelCounts,
            out int total,
            out double revenue,
            out double maxCost, out int maxId,
            out double minCost, out int minId,
            out double avgCost)
        {
            total = count;
            revenue = 0;
            maxCost = 0; maxId = 0;
            minCost = 0; minId = 0;
            avgCost = 0;

            if (count == 0) return;

            for (int i = 0; i < count; i++)
            {
                double cost = Cost(i);
                revenue += cost;

                if (i == 0 || cost > maxCost)
                {
                    maxCost = cost;
                    maxId = ids[i];
                }
                if (i == 0 || cost < minCost)
                {
                    minCost = cost;
                    minId = ids[i];
                }

                int m = FindModelIndex(modelCodes[i]);
                if (m != -1) modelCounts[m]++;
            }
            avgCost = revenue / count; // count > 0 гарантовано перевіркою вище
        }

        static void ShowSummary()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє — підсумків немає.");
                return;
            }
            int[] modelCounts = new int[ModelCount];
            CalcSummary(modelCounts, out int total, out double revenue,
                out double maxCost, out int maxId,
                out double minCost, out int minId,
                out double avgCost);

            Console.WriteLine("=== Підсумки ===");
            Console.WriteLine("Кількість видач: " + total);
            Console.WriteLine("Скільки разів брали кожну модель:");
            for (int j = 0; j < ModelCount; j++)
            {
                Console.WriteLine($"  {refNames[j],-10} — {modelCounts[j]}");
            }
            Console.WriteLine($"Загальний виторг: {revenue:F2}");
            Console.WriteLine($"Найбільша вартість прокату: {maxCost:F2} (видача №{maxId})");
            Console.WriteLine($"Найменша вартість прокату: {minCost:F2} (видача №{minId})");
            Console.WriteLine($"Середня вартість прокату: {avgCost:F2}");
        }

        static void LoadDemoData()
        {
            if (count + 6 > Capacity)
            {
                Console.WriteLine("Не вистачає місця для тестових даних.");
                return;
            }
            AddRaw(1, "Іваненко Олег", new DateTime(2026, 11, 20, 10, 0, 0), 3, 80, 500, true);
            AddRaw(2, "Мельник Ірина", new DateTime(2026, 11, 21, 12, 30, 0), 2, 60, 300, true);
            AddRaw(3, "Ковальчук Андрій", new DateTime(2026, 11, 22, 9, 15, 0), 5, 120, 800, false);
            AddRaw(1, "Петренко Софія", new DateTime(2026, 11, 23, 16, 0, 0), 4, 80, 500, true);
            AddRaw(4, "Бондар Максим", new DateTime(2026, 11, 24, 11, 0, 0), 6, 150, 1500, false);
            AddRaw(2, "Шевченко Ірина", new DateTime(2026, 11, 25, 14, 45, 0), 1, 60, 300, true);
            Console.WriteLine("Додано 6 тестових записів.");
        }
    }
}
