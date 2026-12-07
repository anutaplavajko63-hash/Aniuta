using Lab21_ProkatVelosypediv.Models;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>
/// Формування підсумків: кількість видач кожної моделі та виторг.
/// </summary>
public sealed class ReportService
{
    private readonly ModelService _models;
    private readonly RentalService _rentals;

    public ReportService(ModelService models, RentalService rentals)
    {
        _models = models;
        _rentals = rentals;
    }

    public IReadOnlyList<ModelRentalSummary> BuildModelSummary()
    {
        return _models.All
            .OrderBy(x => x.Code)
            .Select(model =>
            {
                List<Rental> entries = _rentals.All
                    .Where(r => r.BikeModelCode == model.Code).ToList();

                return new ModelRentalSummary(
                    model.Code,
                    model.Name,
                    entries.Count,
                    entries.Sum(r => r.RentalCost),
                    entries.Sum(r => r.Deposit),
                    entries.Count(r => !r.IsReturned),
                    entries.Count(r => r.IsReturned));
            })
            .ToList();
    }

    public double TotalRevenue() =>
        _rentals.All.Sum(x => x.RentalCost);

    public double TotalDepositsHeld() =>
        _rentals.All.Where(x => !x.IsReturned).Sum(x => x.Deposit);

    public int TotalRentals() => _rentals.All.Count;

    public int ReturnedRentals() =>
        _rentals.All.Count(x => x.IsReturned);

    public int OpenRentals() =>
        _rentals.All.Count(x => !x.IsReturned);

    public IEnumerable<Rental> MostPopularRentals()
    {
        var popularCodes = BuildModelSummary()
            .OrderByDescending(x => x.RentalCount)
            .ThenBy(x => x.ModelName)
            .Select(x => x.ModelCode)
            .ToHashSet();

        return _rentals.All
            .OrderBy(x => Array.IndexOf(popularCodes.ToArray(), x.BikeModelCode));
    }

    public string ToCsv()
    {
        var lines = new List<string>
        {
            "Код моделі;Модель;Кількість видач;Виторг;Застави;Не повернено;Повернено"
        };

        foreach (ModelRentalSummary row in BuildModelSummary())
        {
            lines.Add(string.Join(";",
                row.ModelCode,
                Escape(row.ModelName),
                row.RentalCount,
                row.Revenue.ToString("0.00",
                    System.Globalization.CultureInfo.InvariantCulture),
                row.Deposits.ToString("0.00",
                    System.Globalization.CultureInfo.InvariantCulture),
                row.OpenCount,
                row.ReturnedCount));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static string Escape(string value) =>
        "\"" + value.Replace("\"", "\"\"") + "\"";
}

public sealed record ModelRentalSummary(
    int ModelCode,
    string ModelName,
    int RentalCount,
    double Revenue,
    double Deposits,
    int OpenCount,
    int ReturnedCount);
