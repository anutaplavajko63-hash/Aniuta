using System.Globalization;
using System.Text;
using Lab21_ProkatVelosypediv.Models;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>
/// Розширена аналітика для адміністратора пункту прокату.
/// Звіти групують записи за календарними періодами.
/// Групування за категоріями допомагає порівнювати типи велосипедів.
/// Рейтинг клієнтів формується за кількістю оформлених видач.
/// Додаткове сортування забезпечує стабільний порядок однакових результатів.
/// Активною вважається видача, для якої ще не зафіксовано повернення.
/// Планова дата завершення обчислюється додаванням годин до моменту видачі.
/// Застава обліковується окремо від вартості послуги прокату.
/// CSV-файли використовують роздільник крапка з комою для табличних редакторів.
/// Числові значення експортуються з інваріантним десятковим роздільником.
/// Період звіту включає обидві граничні календарні дати.
/// Порожні результати повертаються як порожні колекції, а не як null.
/// Аналітичні методи не змінюють вихідні записи журналу видач.
/// Усі обчислення виконуються на основі журналу видач та довідника моделей.
/// </summary>
public sealed class AdvancedReportService
{
    private readonly ModelService _models;
    private readonly RentalService _rentals;

    public AdvancedReportService(ModelService models, RentalService rentals)
    {
        _models = models;
        _rentals = rentals;
    }

    public IReadOnlyList<MonthlySummary> ByMonth(int year)
    {
        return _rentals.All
            .Where(x => x.IssuedAt.Year == year)
            .GroupBy(x => x.IssuedAt.Month)
            .OrderBy(x => x.Key)
            .Select(g => new MonthlySummary(
                year,
                g.Key,
                g.Count(),
                g.Sum(x => x.RentalCost),
                g.Count(x => x.IsReturned),
                g.Count(x => !x.IsReturned)))
            .ToList();
    }

    public IReadOnlyList<CategorySummary> ByCategory()
    {
        return _models.All
            .GroupBy(x => x.Category)
            .Select(group =>
            {
                var codes = group.Select(x => x.Code).ToHashSet();
                var entries = _rentals.All
                    .Where(x => codes.Contains(x.BikeModelCode))
                    .ToList();

                return new CategorySummary(
                    group.Key,
                    group.Count(),
                    entries.Count,
                    entries.Sum(x => x.RentalCost));
            })
            .OrderByDescending(x => x.Revenue)
            .ToList();
    }

    public IReadOnlyList<ClientSummary> TopClients(int limit = 10)
    {
        if (limit < 1)
            throw new ArgumentOutOfRangeException(nameof(limit));

        return _rentals.All
            .GroupBy(x => x.Client.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new ClientSummary(
                g.Key,
                g.Count(),
                g.Sum(x => x.RentalCost),
                g.Sum(x => x.Hours)))
            .OrderByDescending(x => x.RentalCount)
            .ThenByDescending(x => x.TotalSpent)
            .Take(limit)
            .ToList();
    }

    public IReadOnlyList<ModelRentalSummary> ModelsWithoutRentals()
    {
        var used = _rentals.All.Select(x => x.BikeModelCode).ToHashSet();
        return _models.All
            .Where(x => !used.Contains(x.Code))
            .Select(x => new ModelRentalSummary(
                x.Code, x.Name, 0, 0, 0, 0, 0))
            .ToList();
    }

    public IReadOnlyList<DailySummary> ByDay(DateTime from, DateTime to)
    {
        ValidatePeriod(from, to);
        return _rentals.All
            .Where(x => x.IssuedAt.Date >= from.Date &&
                        x.IssuedAt.Date <= to.Date)
            .GroupBy(x => x.IssuedAt.Date)
            .OrderBy(x => x.Key)
            .Select(g => new DailySummary(
                g.Key,
                g.Count(),
                g.Sum(x => x.RentalCost),
                g.Sum(x => x.Hours)))
            .ToList();
    }

    public IReadOnlyList<Rental> OverdueCandidates(DateTime now)
    {
        return _rentals.All
            .Where(x => !x.IsReturned &&
                        x.IssuedAt.AddHours(x.Hours) < now)
            .OrderBy(x => x.IssuedAt.AddHours(x.Hours))
            .ToList();
    }

    public IReadOnlyList<Rental> ByPriceRange(double minimum, double maximum)
    {
        if (minimum < 0 || maximum < minimum)
            throw new ArgumentException("Некоректний діапазон вартості.");

        return _rentals.All
            .Where(x => x.RentalCost >= minimum &&
                        x.RentalCost <= maximum)
            .OrderBy(x => x.RentalCost)
            .ToList();
    }

    public IReadOnlyList<Rental> ByDuration(int minimumHours, int maximumHours)
    {
        if (minimumHours < 1 || maximumHours < minimumHours)
            throw new ArgumentException("Некоректний діапазон тривалості.");

        return _rentals.All
            .Where(x => x.Hours >= minimumHours &&
                        x.Hours <= maximumHours)
            .OrderBy(x => x.Hours)
            .ToList();
    }

    public IReadOnlyList<YearlySummary> ByYear()
    {
        return _rentals.All
            .GroupBy(x => x.IssuedAt.Year)
            .OrderBy(x => x.Key)
            .Select(g => new YearlySummary(
                g.Key,
                g.Count(),
                g.Sum(x => x.RentalCost),
                g.Average(x => x.Hours)))
            .ToList();
    }

    public decimal AverageRentalCost()
    {
        if (_rentals.All.Count == 0)
            return 0m;

        return Convert.ToDecimal(_rentals.All.Average(x => x.RentalCost));
    }

    public double AverageDuration()
    {
        return _rentals.All.Count == 0
            ? 0
            : _rentals.All.Average(x => x.Hours);
    }

    public Rental? MostExpensiveRental()
    {
        return _rentals.All
            .OrderByDescending(x => x.RentalCost)
            .ThenBy(x => x.Number)
            .FirstOrDefault();
    }

    public Rental? LongestRental()
    {
        return _rentals.All
            .OrderByDescending(x => x.Hours)
            .ThenBy(x => x.Number)
            .FirstOrDefault();
    }

    public IReadOnlyList<HourlySummary> ByIssueHour()
    {
        return _rentals.All
            .GroupBy(x => x.IssuedAt.Hour)
            .OrderBy(x => x.Key)
            .Select(g => new HourlySummary(
                g.Key,
                g.Count(),
                g.Sum(x => x.RentalCost)))
            .ToList();
    }

    public IReadOnlyList<ManufacturerSummary> ByManufacturer()
    {
        var modelLookup = _models.All.ToDictionary(x => x.Code);
        return _rentals.All
            .Where(x => modelLookup.ContainsKey(x.BikeModelCode))
            .GroupBy(x => modelLookup[x.BikeModelCode].Manufacturer)
            .Select(g => new ManufacturerSummary(
                g.Key,
                g.Count(),
                g.Sum(x => x.RentalCost)))
            .OrderByDescending(x => x.RentalCount)
            .ToList();
    }

    public string BuildTextReport(DateTime generatedAt)
    {
        var builder = new StringBuilder();
        builder.AppendLine("ЗВІТ ПРО РОБОТУ ПУНКТУ ПРОКАТУ");
        builder.AppendLine(new string('=', 48));
        builder.AppendLine($"Дата формування: {generatedAt:dd.MM.yyyy HH:mm}");
        builder.AppendLine($"Кількість моделей: {_models.All.Count}");
        builder.AppendLine($"Кількість видач: {_rentals.All.Count}");
        builder.AppendLine($"Повернено: {_rentals.All.Count(x => x.IsReturned)}");
        builder.AppendLine($"Залишається у клієнтів: {_rentals.All.Count(x => !x.IsReturned)}");
        builder.AppendLine($"Загальний виторг: {_rentals.All.Sum(x => x.RentalCost):0.00}");
        builder.AppendLine();
        builder.AppendLine("ПІДСУМОК ЗА МОДЕЛЯМИ");
        builder.AppendLine(new string('-', 48));

        foreach (ModelRentalSummary item in new ReportService(_models, _rentals)
                     .BuildModelSummary())
        {
            builder.AppendLine(
                $"{item.ModelName}: {item.RentalCount} видач, " +
                $"виторг {item.Revenue:0.00}");
        }

        builder.AppendLine();
        builder.AppendLine("КАТЕГОРІЇ");
        foreach (CategorySummary item in ByCategory())
        {
            builder.AppendLine(
                $"{item.Category}: {item.RentalCount} видач, " +
                $"{item.Revenue:0.00}");
        }

        return builder.ToString();
    }

    public string MonthlyCsv(int year)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Рік;Місяць;Кількість видач;Виторг;Повернено;Активні");

        foreach (MonthlySummary row in ByMonth(year))
        {
            builder.AppendLine(string.Join(";",
                row.Year,
                row.Month,
                row.RentalCount,
                Format(row.Revenue),
                row.ReturnedCount,
                row.OpenCount));
        }

        return builder.ToString();
    }

    public string ClientsCsv(int limit = 100)
    {
        var builder = new StringBuilder();
        builder.AppendLine("Клієнт;Кількість видач;Витрачено;Годин");

        foreach (ClientSummary row in TopClients(limit))
        {
            builder.AppendLine(string.Join(";",
                Csv(row.Client),
                row.RentalCount,
                Format(row.TotalSpent),
                row.TotalHours));
        }

        return builder.ToString();
    }

    public string CategoriesCsv()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Категорія;Кількість моделей;Кількість видач;Виторг");

        foreach (CategorySummary row in ByCategory())
        {
            builder.AppendLine(string.Join(";",
                Csv(row.Category),
                row.ModelCount,
                row.RentalCount,
                Format(row.Revenue)));
        }

        return builder.ToString();
    }

    public IReadOnlyList<Rental> FindByClientAndPeriod(
        string client, DateTime from, DateTime to)
    {
        ValidatePeriod(from, to);
        if (string.IsNullOrWhiteSpace(client))
            throw new ArgumentException("Вкажіть клієнта.");

        return _rentals.All
            .Where(x => x.Client.Contains(client,
                StringComparison.OrdinalIgnoreCase))
            .Where(x => x.IssuedAt.Date >= from.Date &&
                        x.IssuedAt.Date <= to.Date)
            .OrderBy(x => x.IssuedAt)
            .ToList();
    }

    public IReadOnlyList<Rental> FindOpenByModel(int modelCode)
    {
        return _rentals.All
            .Where(x => x.BikeModelCode == modelCode && !x.IsReturned)
            .OrderBy(x => x.IssuedAt)
            .ToList();
    }

    public IReadOnlyDictionary<int, double> RevenueByModelCode()
    {
        return _rentals.All
            .GroupBy(x => x.BikeModelCode)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.RentalCost));
    }

    public IReadOnlyDictionary<int, int> CountByModelCode()
    {
        return _rentals.All
            .GroupBy(x => x.BikeModelCode)
            .ToDictionary(g => g.Key, g => g.Count());
    }

    public IReadOnlyList<Rental> RecentRentals(int count = 10)
    {
        if (count < 1)
            throw new ArgumentOutOfRangeException(nameof(count));

        return _rentals.All
            .OrderByDescending(x => x.IssuedAt)
            .ThenByDescending(x => x.Number)
            .Take(count)
            .ToList();
    }

    public IReadOnlyList<Rental> ReturnedBetween(DateTime from, DateTime to)
    {
        ValidatePeriod(from, to);
        return _rentals.All
            .Where(x => x.IsReturned)
            .Where(x => x.IssuedAt.Date >= from.Date &&
                        x.IssuedAt.Date <= to.Date)
            .OrderBy(x => x.IssuedAt)
            .ToList();
    }

    public IReadOnlyList<Rental> NotReturnedBetween(DateTime from, DateTime to)
    {
        ValidatePeriod(from, to);
        return _rentals.All
            .Where(x => !x.IsReturned)
            .Where(x => x.IssuedAt.Date >= from.Date &&
                        x.IssuedAt.Date <= to.Date)
            .OrderBy(x => x.IssuedAt)
            .ToList();
    }

    public IReadOnlyList<BikeModel> ModelsByManufacturer(string manufacturer)
    {
        if (string.IsNullOrWhiteSpace(manufacturer))
            return Array.Empty<BikeModel>();

        return _models.All
            .Where(x => x.Manufacturer.Contains(manufacturer,
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Name)
            .ToList();
    }

    public IReadOnlyList<BikeModel> ModelsByCategory(string category)
    {
        if (string.IsNullOrWhiteSpace(category))
            return Array.Empty<BikeModel>();

        return _models.All
            .Where(x => x.Category.Equals(category,
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Name)
            .ToList();
    }

    public IReadOnlyList<BikeModel> InactiveModels()
    {
        return _models.All
            .Where(x => !x.IsActive)
            .OrderBy(x => x.Name)
            .ToList();
    }

    public IReadOnlyList<BikeModel> ActiveModels()
    {
        return _models.All
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToList();
    }

    public double RevenueForPeriod(DateTime from, DateTime to)
    {
        ValidatePeriod(from, to);
        return _rentals.All
            .Where(x => x.IssuedAt.Date >= from.Date &&
                        x.IssuedAt.Date <= to.Date)
            .Sum(x => x.RentalCost);
    }

    public int CountForPeriod(DateTime from, DateTime to)
    {
        ValidatePeriod(from, to);
        return _rentals.All.Count(x =>
            x.IssuedAt.Date >= from.Date &&
            x.IssuedAt.Date <= to.Date);
    }

    public double DepositsForOpenRentals()
    {
        return _rentals.All
            .Where(x => !x.IsReturned)
            .Sum(x => x.Deposit);
    }

    public double DepositsForReturnedRentals()
    {
        return _rentals.All
            .Where(x => x.IsReturned)
            .Sum(x => x.Deposit);
    }

    public decimal RevenueAsDecimal()
    {
        return _rentals.All.Aggregate(
            0m,
            (total, item) => total +
                Convert.ToDecimal(item.Hours) *
                Convert.ToDecimal(item.HourlyRate));
    }

    public string SummaryForConsole()
    {
        return string.Join(Environment.NewLine,
            $"Видач усього: {_rentals.All.Count}",
            $"Виторг: {RevenueAsDecimal():0.00}",
            $"Середня тривалість: {AverageDuration():0.0} год.",
            $"Середня вартість: {AverageRentalCost():0.00}",
            $"Активні видачі: {_rentals.All.Count(x => !x.IsReturned)}");
    }

    private static void ValidatePeriod(DateTime from, DateTime to)
    {
        if (to.Date < from.Date)
            throw new ArgumentException("Кінець періоду раніше початку.");
    }

    private static string Format(double value) =>
        value.ToString("0.00", CultureInfo.InvariantCulture);

    private static string Csv(string value) =>
        "\"" + value.Replace("\"", "\"\"") + "\"";
}

public sealed record MonthlySummary(
    int Year, int Month, int RentalCount, double Revenue,
    int ReturnedCount, int OpenCount);

public sealed record CategorySummary(
    string Category, int ModelCount, int RentalCount, double Revenue);

public sealed record ClientSummary(
    string Client, int RentalCount, double TotalSpent, int TotalHours);

public sealed record DailySummary(
    DateTime Date, int RentalCount, double Revenue, int TotalHours);

public sealed record YearlySummary(
    int Year, int RentalCount, double Revenue, double AverageHours);

public sealed record HourlySummary(
    int Hour, int RentalCount, double Revenue);

public sealed record ManufacturerSummary(
    string Manufacturer, int RentalCount, double Revenue);
