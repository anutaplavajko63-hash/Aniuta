using Lab21_ProkatVelosypediv.Models;
using Lab21_ProkatVelosypediv.Services;

namespace Lab21_ProkatVelosypediv;

/// <summary>
/// Лабораторна робота №21. Інформаційна система «Прокат велосипедів».
/// Сутності: Користувач, Видача, Модель велосипеда.
/// Підсумок: кількість видач кожної моделі та загальний виторг.
/// </summary>
internal static class Program
{
    private static JsonStorage _storage = null!;
    private static ModelService _models = null!;
    private static RentalService _rentals = null!;
    private static ReportService _reports = null!;
    private static UserService _users = null!;
    private static bool _running = true;

    private static void Main()
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Initialize();
        RunMainMenu();
        Shutdown();
    }

    private static void Initialize()
    {
        string dataPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Lab21_ProkatVelosypediv",
            "Data");

        _storage = new JsonStorage(dataPath);
        _models = new ModelService(_storage);
        _rentals = new RentalService(_storage, _models);
        _reports = new ReportService(_models, _rentals);
        _users = new UserService(_storage);
    }

    private static void RunMainMenu()
    {
        while (_running)
        {
            ConsoleUi.Header("ПРОКАТ ВЕЛОСИПЕДІВ");
            Console.WriteLine("1. Переглянути довідник моделей");
            Console.WriteLine("2. Керування моделями велосипедів");
            Console.WriteLine("3. Переглянути всі видачі");
            Console.WriteLine("4. Керування видачами");
            Console.WriteLine("5. Пошук");
            Console.WriteLine("6. Підсумкові звіти");
            Console.WriteLine("7. Експорт звіту у CSV");
            Console.WriteLine("8. Керування користувачами");
            Console.WriteLine("9. Інформація про програму");
            Console.WriteLine("0. Вихід");
            Console.WriteLine();

            int choice = ConsoleUi.ReadInt("Ваш вибір: ", 0, 9);
            switch (choice)
            {
                case 1: ShowModels(); break;
                case 2: RunModelMenu(); break;
                case 3: ShowRentals(); break;
                case 4: RunRentalMenu(); break;
                case 5: RunSearchMenu(); break;
                case 6: RunReportsMenu(); break;
                case 7: ExportReport(); break;
                case 8: RunUserMenu(); break;
                case 9: ShowAbout(); break;
                case 0: _running = false; break;
            }
        }
    }

    private static void ShowModels()
    {
        ConsoleUi.Header("ДОВІДНИК МОДЕЛЕЙ");
        ConsoleUi.PrintModels(_models.All);
        ConsoleUi.Pause();
    }

    private static void RunModelMenu()
    {
        bool back = false;
        while (!back)
        {
            ConsoleUi.Header("КЕРУВАННЯ МОДЕЛЯМИ");
            Console.WriteLine("1. Додати модель");
            Console.WriteLine("2. Редагувати модель");
            Console.WriteLine("3. Активувати / деактивувати модель");
            Console.WriteLine("4. Видалити модель");
            Console.WriteLine("5. Переглянути активні моделі");
            Console.WriteLine("0. Назад");
            int choice = ConsoleUi.ReadInt("Ваш вибір: ", 0, 5);

            switch (choice)
            {
                case 1: AddModel(); break;
                case 2: EditModel(); break;
                case 3: ToggleModel(); break;
                case 4: DeleteModel(); break;
                case 5: ShowActiveModels(); break;
                case 0: back = true; break;
            }
        }
    }

    private static void AddModel()
    {
        ConsoleUi.Header("ДОДАВАННЯ МОДЕЛІ");
        try
        {
            string name = ConsoleUi.ReadText("Назва моделі: ");
            string maker = ConsoleUi.ReadText("Виробник: ");
            string category = ConsoleUi.ReadText("Категорія: ");
            int year = ConsoleUi.ReadInt("Рік випуску: ", 1990, 2100);
            string description = ConsoleUi.ReadText("Опис (можна пропустити): ", true);
            BikeModel model = _models.Add(name, maker, category, year, description);
            ConsoleUi.Success($"Модель додано. Код: {model.Code}");
        }
        catch (ArgumentException ex)
        {
            ConsoleUi.Error(ex.Message);
        }
        ConsoleUi.Pause();
    }

    private static void EditModel()
    {
        ConsoleUi.Header("РЕДАГУВАННЯ МОДЕЛІ");
        ConsoleUi.PrintModels(_models.All);
        int code = ConsoleUi.ReadInt("Код моделі: ", 1, int.MaxValue);
        BikeModel? model = _models.Find(code);
        if (model is null)
        {
            ConsoleUi.Error("Модель не знайдено.");
            ConsoleUi.Pause();
            return;
        }

        string name = ConsoleUi.ReadText($"Назва [{model.Name}]: ");
        string maker = ConsoleUi.ReadText($"Виробник [{model.Manufacturer}]: ");
        string category = ConsoleUi.ReadText($"Категорія [{model.Category}]: ");
        int year = ConsoleUi.ReadInt($"Рік [{model.ModelYear}]: ", 1990, 2100);
        string description = ConsoleUi.ReadText("Опис: ", true);

        if (_models.Update(code, name, maker, category, year, description))
            ConsoleUi.Success("Дані моделі оновлено.");
        else
            ConsoleUi.Error("Не вдалося оновити модель.");

        ConsoleUi.Pause();
    }

    private static void ToggleModel()
    {
        ConsoleUi.Header("ЗМІНА СТАТУСУ МОДЕЛІ");
        ConsoleUi.PrintModels(_models.All);
        int code = ConsoleUi.ReadInt("Код моделі: ", 1, int.MaxValue);
        BikeModel? model = _models.Find(code);
        if (model is null)
        {
            ConsoleUi.Error("Модель не знайдено.");
        }
        else
        {
            bool next = !model.IsActive;
            _models.SetActive(code, next);
            ConsoleUi.Success(next ? "Модель активована." : "Модель деактивована.");
        }
        ConsoleUi.Pause();
    }

    private static void DeleteModel()
    {
        ConsoleUi.Header("ВИДАЛЕННЯ МОДЕЛІ");
        ConsoleUi.PrintModels(_models.All);
        int code = ConsoleUi.ReadInt("Код моделі: ", 1, int.MaxValue);

        if (_rentals.All.Any(x => x.BikeModelCode == code))
        {
            ConsoleUi.Error("Модель має історію видач. Замість видалення деактивуйте її.");
        }
        else if (ConsoleUi.Confirm("Видалити модель?") && _models.Remove(code))
        {
            ConsoleUi.Success("Модель видалено.");
        }
        else
        {
            ConsoleUi.Error("Модель не видалено або код не знайдено.");
        }
        ConsoleUi.Pause();
    }

    private static void ShowActiveModels()
    {
        ConsoleUi.Header("АКТИВНІ МОДЕЛІ");
        ConsoleUi.PrintModels(_models.Active());
        ConsoleUi.Pause();
    }

    private static void ShowRentals()
    {
        ConsoleUi.Header("УСІ ВИДАЧІ");
        ConsoleUi.PrintRentals(_rentals.All, _models);
        ConsoleUi.Pause();
    }

    private static void RunRentalMenu()
    {
        bool back = false;
        while (!back)
        {
            ConsoleUi.Header("КЕРУВАННЯ ВИДАЧАМИ");
            Console.WriteLine("1. Оформити нову видачу");
            Console.WriteLine("2. Позначити велосипед поверненим");
            Console.WriteLine("3. Редагувати видачу");
            Console.WriteLine("4. Видалити видачу");
            Console.WriteLine("5. Переглянути неповернені велосипеди");
            Console.WriteLine("0. Назад");
            int choice = ConsoleUi.ReadInt("Ваш вибір: ", 0, 5);

            switch (choice)
            {
                case 1: AddRental(); break;
                case 2: ReturnRental(); break;
                case 3: EditRental(); break;
                case 4: DeleteRental(); break;
                case 5: ShowOpenRentals(); break;
                case 0: back = true; break;
            }
        }
    }

    private static void AddRental()
    {
        ConsoleUi.Header("НОВА ВИДАЧА");
        ConsoleUi.PrintModels(_models.Active());
        try
        {
            int modelCode = ConsoleUi.ReadInt("Код моделі: ", 1, int.MaxValue);
            string client = ConsoleUi.ReadText("Клієнт: ");
            DateTime issued = ConsoleUi.ReadDate("Дата і час (дд.мм.рррр гг:хх): ");
            int hours = ConsoleUi.ReadInt("Кількість годин: ", 1, 720);
            double rate = ConsoleUi.ReadDouble("Тариф за годину: ", 0.01, 100000);
            double deposit = ConsoleUi.ReadDouble("Застава: ", 0, 1000000);

            Rental rental = _rentals.Add(modelCode, client, issued,
                hours, rate, deposit);
            ConsoleUi.Success($"Видачу №{rental.Number} зареєстровано.");
            Console.WriteLine($"Вартість прокату: {rental.RentalCost:0.00}");
        }
        catch (ArgumentException ex)
        {
            ConsoleUi.Error(ex.Message);
        }
        ConsoleUi.Pause();
    }

    private static void ReturnRental()
    {
        ConsoleUi.Header("ПОВЕРНЕННЯ ВЕЛОСИПЕДА");
        ConsoleUi.PrintRentals(_rentals.ActiveRentals(), _models);
        int number = ConsoleUi.ReadInt("Номер видачі: ", 1, int.MaxValue);
        if (_rentals.MarkReturned(number))
            ConsoleUi.Success("Видачу позначено як повернену.");
        else
            ConsoleUi.Error("Видачу не знайдено або її вже повернено.");
        ConsoleUi.Pause();
    }

    private static void EditRental()
    {
        ConsoleUi.Header("РЕДАГУВАННЯ ВИДАЧІ");
        ConsoleUi.PrintRentals(_rentals.All, _models);
        int number = ConsoleUi.ReadInt("Номер видачі: ", 1, int.MaxValue);
        Rental? rental = _rentals.Find(number);
        if (rental is null)
        {
            ConsoleUi.Error("Видачу не знайдено.");
            ConsoleUi.Pause();
            return;
        }

        string client = ConsoleUi.ReadText($"Клієнт [{rental.Client}]: ");
        int hours = ConsoleUi.ReadInt($"Години [{rental.Hours}]: ", 1, 720);
        double rate = ConsoleUi.ReadDouble($"Тариф [{rental.HourlyRate}]: ", 0.01, 100000);
        double deposit = ConsoleUi.ReadDouble($"Застава [{rental.Deposit}]: ", 0, 1000000);

        if (_rentals.Update(number, client, hours, rate, deposit))
            ConsoleUi.Success("Видачу оновлено.");
        else
            ConsoleUi.Error("Не вдалося оновити видачу.");
        ConsoleUi.Pause();
    }

    private static void DeleteRental()
    {
        ConsoleUi.Header("ВИДАЛЕННЯ ВИДАЧІ");
        ConsoleUi.PrintRentals(_rentals.All, _models);
        int number = ConsoleUi.ReadInt("Номер видачі: ", 1, int.MaxValue);
        if (ConsoleUi.Confirm("Видалити запис?") && _rentals.Delete(number))
            ConsoleUi.Success("Запис видалено.");
        else
            ConsoleUi.Error("Запис не видалено або не знайдено.");
        ConsoleUi.Pause();
    }

    private static void ShowOpenRentals()
    {
        ConsoleUi.Header("НЕПОВЕРНЕНІ ВЕЛОСИПЕДИ");
        ConsoleUi.PrintRentals(_rentals.ActiveRentals(), _models);
        Console.WriteLine($"Усього неповернених видач: {_reports.OpenRentals()}");
        ConsoleUi.Pause();
    }

    private static void RunSearchMenu()
    {
        bool back = false;
        while (!back)
        {
            ConsoleUi.Header("ПОШУК");
            Console.WriteLine("1. За номером видачі");
            Console.WriteLine("2. За ім'ям клієнта");
            Console.WriteLine("3. За кодом моделі");
            Console.WriteLine("4. За датою");
            Console.WriteLine("0. Назад");
            int choice = ConsoleUi.ReadInt("Ваш вибір: ", 0, 4);

            switch (choice)
            {
                case 1: SearchByNumber(); break;
                case 2: SearchByClient(); break;
                case 3: SearchByModel(); break;
                case 4: SearchByDate(); break;
                case 0: back = true; break;
            }
        }
    }

    private static void SearchByNumber()
    {
        ConsoleUi.Header("ПОШУК ЗА НОМЕРОМ");
        int number = ConsoleUi.ReadInt("Номер: ", 1, int.MaxValue);
        Rental? rental = _rentals.Find(number);
        if (rental is null)
            ConsoleUi.Error("Запис не знайдено.");
        else
            ConsoleUi.PrintRentals(new[] { rental }, _models);
        ConsoleUi.Pause();
    }

    private static void SearchByClient()
    {
        ConsoleUi.Header("ПОШУК ЗА КЛІЄНТОМ");
        string name = ConsoleUi.ReadText("Ім'я або частина імені: ");
        var found = _rentals.ByClient(name).ToList();
        if (found.Count == 0)
            Console.WriteLine("Нічого не знайдено.");
        else
            ConsoleUi.PrintRentals(found, _models);
        ConsoleUi.Pause();
    }

    private static void SearchByModel()
    {
        ConsoleUi.Header("ПОШУК ЗА МОДЕЛЛЮ");
        ConsoleUi.PrintModels(_models.All);
        int code = ConsoleUi.ReadInt("Код моделі: ", 1, int.MaxValue);
        var found = _rentals.All.Where(x => x.BikeModelCode == code).ToList();
        ConsoleUi.PrintRentals(found, _models);
        ConsoleUi.Pause();
    }

    private static void SearchByDate()
    {
        ConsoleUi.Header("ПОШУК ЗА ДАТОЮ");
        DateTime date = ConsoleUi.ReadDate("Дата (дд.мм.рррр): ");
        var found = _rentals.All
            .Where(x => x.IssuedAt.Date == date.Date)
            .OrderBy(x => x.IssuedAt)
            .ToList();
        ConsoleUi.PrintRentals(found, _models);
        ConsoleUi.Pause();
    }

    private static void RunReportsMenu()
    {
        bool back = false;
        while (!back)
        {
            ConsoleUi.Header("ПІДСУМКОВІ ЗВІТИ");
            Console.WriteLine("1. Кількість видач кожної моделі та виторг");
            Console.WriteLine("2. Загальна статистика");
            Console.WriteLine("3. Найпопулярніша модель");
            Console.WriteLine("4. Видачі за період");
            Console.WriteLine("0. Назад");
            int choice = ConsoleUi.ReadInt("Ваш вибір: ", 0, 4);

            switch (choice)
            {
                case 1: ShowModelSummary(); break;
                case 2: ShowGeneralStatistics(); break;
                case 3: ShowMostPopularModel(); break;
                case 4: ShowPeriodReport(); break;
                case 0: back = true; break;
            }
        }
    }

    private static void ShowModelSummary()
    {
        ConsoleUi.Header("ВИДАЧІ ЗА МОДЕЛЯМИ");
        Console.WriteLine("Код | Модель                 | Кількість | Виторг       | Застави");
        Console.WriteLine(new string('-', 76));
        foreach (ModelRentalSummary row in _reports.BuildModelSummary())
        {
            Console.WriteLine($"{row.ModelCode,3} | {row.ModelName,-22} | " +
                              $"{row.RentalCount,9} | {row.Revenue,12:0.00} | " +
                              $"{row.Deposits,10:0.00}");
        }

        Console.WriteLine();
        Console.WriteLine($"Загальний виторг: {_reports.TotalRevenue():0.00}");
        ConsoleUi.Pause();
    }

    private static void ShowGeneralStatistics()
    {
        ConsoleUi.Header("ЗАГАЛЬНА СТАТИСТИКА");
        Console.WriteLine($"Усього видач:             {_reports.TotalRentals()}");
        Console.WriteLine($"Повернених велосипедів:   {_reports.ReturnedRentals()}");
        Console.WriteLine($"Неповернених велосипедів: {_reports.OpenRentals()}");
        Console.WriteLine($"Загальний виторг:         {_reports.TotalRevenue():0.00}");
        Console.WriteLine($"Застави за активними:     {_reports.TotalDepositsHeld():0.00}");
        ConsoleUi.Pause();
    }

    private static void ShowMostPopularModel()
    {
        ConsoleUi.Header("НАЙПОПУЛЯРНІША МОДЕЛЬ");
        ModelRentalSummary? best = _reports.BuildModelSummary()
            .OrderByDescending(x => x.RentalCount)
            .ThenBy(x => x.ModelName)
            .FirstOrDefault();

        if (best is null || best.RentalCount == 0)
            Console.WriteLine("Поки що немає видач.");
        else
            Console.WriteLine($"{best.ModelName}: {best.RentalCount} видач(і).");
        ConsoleUi.Pause();
    }

    private static void ShowPeriodReport()
    {
        ConsoleUi.Header("ЗВІТ ЗА ПЕРІОД");
        DateTime from = ConsoleUi.ReadDate("Початкова дата: ");
        DateTime to = ConsoleUi.ReadDate("Кінцева дата: ");
        if (to.Date < from.Date)
        {
            ConsoleUi.Error("Кінцева дата не може бути раніше початкової.");
            ConsoleUi.Pause();
            return;
        }

        var result = _rentals.All
            .Where(x => x.IssuedAt.Date >= from.Date &&
                        x.IssuedAt.Date <= to.Date)
            .OrderBy(x => x.IssuedAt)
            .ToList();

        ConsoleUi.PrintRentals(result, _models);
        Console.WriteLine($"Кількість записів: {result.Count}");
        Console.WriteLine($"Виторг за період: {result.Sum(x => x.RentalCost):0.00}");
        ConsoleUi.Pause();
    }

    private static void ExportReport()
    {
        ConsoleUi.Header("ЕКСПОРТ CSV");
        try
        {
            string folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Lab21_Reports");
            Directory.CreateDirectory(folder);
            string file = Path.Combine(folder,
                "rentals-by-model-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".csv");
            File.WriteAllText(file, _reports.ToCsv(),
                new System.Text.UTF8Encoding(true));
            ConsoleUi.Success("Звіт збережено:");
            Console.WriteLine(file);
        }
        catch (IOException ex)
        {
            ConsoleUi.Error("Не вдалося записати файл: " + ex.Message);
        }
        ConsoleUi.Pause();
    }

    private static void RunUserMenu()
    {
        bool back = false;
        while (!back)
        {
            ConsoleUi.Header("КЕРУВАННЯ КОРИСТУВАЧАМИ");
            Console.WriteLine("1. Переглянути користувачів");
            Console.WriteLine("2. Додати користувача");
            Console.WriteLine("3. Змінити ім'я або роль");
            Console.WriteLine("4. Активувати / деактивувати");
            Console.WriteLine("5. Видалити користувача");
            Console.WriteLine("0. Назад");
            int choice = ConsoleUi.ReadInt("Ваш вибір: ", 0, 5);
            switch (choice)
            {
                case 1:
                    foreach (User user in _users.All)
                        Console.WriteLine($"{user.Id}. {user.Login} | {user.DisplayName} | {user.Role} | {(user.IsActive ? "активний" : "неактивний")}");
                    ConsoleUi.Pause();
                    break;
                case 2: AddUser(); break;
                case 3: EditUser(); break;
                case 4: ToggleUser(); break;
                case 5: DeleteUser(); break;
                case 0: back = true; break;
            }
        }
    }

    private static void AddUser()
    {
        ConsoleUi.Header("ДОДАВАННЯ КОРИСТУВАЧА");
        try
        {
            string login = ConsoleUi.ReadText("Логін: ");
            string name = ConsoleUi.ReadText("Ім'я користувача: ");
            Console.WriteLine("1. Оператор");
            Console.WriteLine("2. Адміністратор");
            int roleChoice = ConsoleUi.ReadInt("Роль: ", 1, 2);
            string role = roleChoice == 1 ? "Оператор" : "Адміністратор";
            User user = _users.Add(login, name, role);
            ConsoleUi.Success($"Користувача створено. ID: {user.Id}");
        }
        catch (ArgumentException ex) { ConsoleUi.Error(ex.Message); }
        ConsoleUi.Pause();
    }

    private static void EditUser()
    {
        ConsoleUi.Header("РЕДАГУВАННЯ КОРИСТУВАЧА");
        foreach (User user in _users.All)
            Console.WriteLine($"{user.Id}. {user.Login} | {user.DisplayName} | {user.Role}");
        int id = ConsoleUi.ReadInt("ID користувача: ", 1, int.MaxValue);
        User? selected = _users.Find(id);
        if (selected is null)
        {
            ConsoleUi.Error("Користувача не знайдено.");
            ConsoleUi.Pause();
            return;
        }
        string name = ConsoleUi.ReadText($"Ім'я [{selected.DisplayName}]: ");
        Console.WriteLine("1. Оператор");
        Console.WriteLine("2. Адміністратор");
        int roleChoice = ConsoleUi.ReadInt("Нова роль: ", 1, 2);
        string role = roleChoice == 1 ? "Оператор" : "Адміністратор";
        if (_users.Update(id, name, role)) ConsoleUi.Success("Користувача оновлено.");
        else ConsoleUi.Error("Не вдалося оновити користувача.");
        ConsoleUi.Pause();
    }

    private static void ToggleUser()
    {
        ConsoleUi.Header("ЗМІНА СТАТУСУ КОРИСТУВАЧА");
        foreach (User user in _users.All)
            Console.WriteLine($"{user.Id}. {user.Login} | {(user.IsActive ? "активний" : "неактивний")}");
        int id = ConsoleUi.ReadInt("ID користувача: ", 1, int.MaxValue);
        User? user = _users.Find(id);
        if (user is null) ConsoleUi.Error("Користувача не знайдено.");
        else if (_users.SetActive(id, !user.IsActive)) ConsoleUi.Success("Статус користувача змінено.");
        ConsoleUi.Pause();
    }

    private static void DeleteUser()
    {
        ConsoleUi.Header("ВИДАЛЕННЯ КОРИСТУВАЧА");
        foreach (User user in _users.All)
            Console.WriteLine($"{user.Id}. {user.Login} | {user.DisplayName}");
        int id = ConsoleUi.ReadInt("ID користувача: ", 1, int.MaxValue);
        if (_users.Remove(id)) ConsoleUi.Success("Користувача видалено.");
        else ConsoleUi.Error("Не вдалося видалити користувача. Системного оператора видаляти не можна.");
        ConsoleUi.Pause();
    }

    private static void ShowAbout()
    {
        ConsoleUi.Header("ПРО ПРОГРАМУ");
        Console.WriteLine("Назва: Інформаційна система «Прокат велосипедів»");
        Console.WriteLine("Лабораторна робота: №21");
        Console.WriteLine("Мова програмування: C#");
        Console.WriteLine("Платформа: .NET 8");
        Console.WriteLine("Зберігання: JSON-файли на локальному комп'ютері");
        Console.WriteLine();
        Console.WriteLine("Система дозволяє вести довідник моделей,");
        Console.WriteLine("реєструвати видачі, фіксувати повернення,");
        Console.WriteLine("шукати записи та формувати підсумкові звіти.");
        ConsoleUi.Pause();
    }

    private static void Shutdown()
    {
        _models.Save();
        _rentals.Save();
        _users.Save();
        Console.WriteLine();
        Console.WriteLine("Дані збережено. До побачення!");
    }
}
