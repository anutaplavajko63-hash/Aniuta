using Lab21_ProkatVelosypediv.Models;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>
/// Реєстрація та супровід видач велосипедів.
/// </summary>
public sealed class RentalService
{
    private readonly List<Rental> _rentals;
    private readonly JsonStorage _storage;
    private readonly ModelService _models;
    private int _nextNumber;

    public RentalService(JsonStorage storage, ModelService models)
    {
        _storage = storage;
        _models = models;
        _rentals = storage.Load<Rental>("rentals.json");
        _nextNumber = _rentals.Count == 0 ? 1 : _rentals.Max(x => x.Number) + 1;
        if (_rentals.Count == 0)
        {
            Seed();
            Save();
        }
    }

    public IReadOnlyList<Rental> All => _rentals.AsReadOnly();

    public Rental? Find(int number) =>
        _rentals.FirstOrDefault(x => x.Number == number);

    public IEnumerable<Rental> ActiveRentals() =>
        _rentals.Where(x => !x.IsReturned).OrderBy(x => x.IssuedAt);

    public IEnumerable<Rental> ByClient(string client) =>
        _rentals.Where(x => x.Client.Contains(client,
            StringComparison.OrdinalIgnoreCase));

    public Rental Add(int modelCode, string client, DateTime issuedAt,
        int hours, double hourlyRate, double deposit)
    {
        if (_models.Find(modelCode) is not { IsActive: true })
            throw new ArgumentException("Виберіть активну модель велосипеда.");
        if (string.IsNullOrWhiteSpace(client))
            throw new ArgumentException("Вкажіть ім'я клієнта.");
        if (hours <= 0 || hours > 720)
            throw new ArgumentOutOfRangeException(nameof(hours),
                "Кількість годин має бути від 1 до 720.");
        if (!ValidationService.IsValidMoney(hourlyRate) ||
            hourlyRate <= 0 || hourlyRate > 100000)
            throw new ArgumentOutOfRangeException(nameof(hourlyRate),
                "Тариф має бути додатним скінченним числом.");
        if (!ValidationService.IsValidMoney(deposit) || deposit > 1000000)
            throw new ArgumentOutOfRangeException(nameof(deposit),
                "Застава має бути невід'ємним скінченним числом.");
        if (issuedAt > DateTime.Now.AddMinutes(5))
            throw new ArgumentException("Дата видачі не може бути в майбутньому.");

        var rental = new Rental
        {
            Number = _nextNumber++,
            BikeModelCode = modelCode,
            Client = client.Trim(),
            IssuedAt = issuedAt,
            Hours = hours,
            HourlyRate = hourlyRate,
            Deposit = deposit,
            IsReturned = false
        };

        _rentals.Add(rental);
        Save();
        return rental;
    }

    public bool MarkReturned(int number)
    {
        Rental? rental = Find(number);
        if (rental is null || rental.IsReturned)
            return false;

        rental.IsReturned = true;
        Save();
        return true;
    }

    public bool Update(int number, string client, int hours,
        double rate, double deposit)
    {
        Rental? rental = Find(number);
        if (rental is null)
            return false;
        if (string.IsNullOrWhiteSpace(client))
            throw new ArgumentException("Ім'я клієнта обов'язкове.");
        if (!ValidationService.IsValidHours(hours))
            throw new ArgumentOutOfRangeException(nameof(hours),
                "Кількість годин має бути від 1 до 720.");
        if (!ValidationService.IsValidMoney(rate) || rate <= 0 || rate > 100000)
            throw new ArgumentOutOfRangeException(nameof(rate),
                "Тариф має бути додатним скінченним числом.");
        if (!ValidationService.IsValidMoney(deposit) || deposit > 1000000)
            throw new ArgumentOutOfRangeException(nameof(deposit),
                "Застава має бути невід'ємним скінченним числом.");

        rental.Client = client.Trim();
        rental.Hours = hours;
        rental.HourlyRate = rate;
        rental.Deposit = deposit;
        Save();
        return true;
    }

    public bool Delete(int number)
    {
        Rental? rental = Find(number);
        if (rental is null)
            return false;

        _rentals.Remove(rental);
        Save();
        return true;
    }

    public void Save() => _storage.Save("rentals.json", _rentals);

    private void Seed()
    {
        DateTime today = DateTime.Today;
        _rentals.Add(new Rental
        {
            Number = _nextNumber++,
            BikeModelCode = 1,
            Client = "Олена Коваль",
            IssuedAt = today.AddHours(9),
            Hours = 3,
            HourlyRate = 80,
            Deposit = 500,
            IsReturned = true
        });
        _rentals.Add(new Rental
        {
            Number = _nextNumber++,
            BikeModelCode = 2,
            Client = "Андрій Мельник",
            IssuedAt = today.AddHours(11),
            Hours = 5,
            HourlyRate = 120,
            Deposit = 1000,
            IsReturned = false
        });
        _rentals.Add(new Rental
        {
            Number = _nextNumber++,
            BikeModelCode = 1,
            Client = "Марія Бойко",
            IssuedAt = today.AddDays(-1).AddHours(10),
            Hours = 2,
            HourlyRate = 80,
            Deposit = 500,
            IsReturned = true
        });
    }
}
