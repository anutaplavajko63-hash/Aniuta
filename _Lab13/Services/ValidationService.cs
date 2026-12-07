using Lab21_ProkatVelosypediv.Models;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>
/// Централізовані правила перевірки даних предметної області.
/// </summary>
public static class ValidationService
{
    public static ValidationResult ValidateModel(BikeModel model)
    {
        var errors = new List<string>();

        if (model.Code <= 0)
            errors.Add("Код моделі має бути додатним.");
        if (string.IsNullOrWhiteSpace(model.Name))
            errors.Add("Назва моделі обов'язкова.");
        if (string.IsNullOrWhiteSpace(model.Manufacturer))
            errors.Add("Виробник обов'язковий.");
        if (string.IsNullOrWhiteSpace(model.Category))
            errors.Add("Категорія обов'язкова.");
        if (model.ModelYear < 1990 || model.ModelYear > DateTime.Now.Year + 1)
            errors.Add("Рік моделі поза допустимим діапазоном.");
        if (model.Name.Length > 80)
            errors.Add("Назва не може бути довшою за 80 символів.");
        if (model.Description.Length > 500)
            errors.Add("Опис не може бути довшим за 500 символів.");

        return new ValidationResult(errors.Count == 0, errors);
    }

    public static ValidationResult ValidateRental(
        Rental rental, IReadOnlyCollection<BikeModel> models)
    {
        var errors = new List<string>();

        if (rental.Number <= 0)
            errors.Add("Номер видачі має бути додатним.");
        if (!models.Any(x => x.Code == rental.BikeModelCode))
            errors.Add("Модель із таким кодом не існує.");
        if (string.IsNullOrWhiteSpace(rental.Client))
            errors.Add("Не вказано клієнта.");
        if (rental.Client.Length > 120)
            errors.Add("Ім'я клієнта задовге.");
        if (rental.IssuedAt == default)
            errors.Add("Не вказано дату видачі.");
        if (rental.Hours < 1 || rental.Hours > 720)
            errors.Add("Кількість годин має бути від 1 до 720.");
        if (double.IsNaN(rental.HourlyRate) ||
            double.IsInfinity(rental.HourlyRate) ||
            rental.HourlyRate <= 0)
            errors.Add("Тариф має бути додатним числом.");
        if (double.IsNaN(rental.Deposit) ||
            double.IsInfinity(rental.Deposit) ||
            rental.Deposit < 0)
            errors.Add("Застава не може бути від'ємною.");

        return new ValidationResult(errors.Count == 0, errors);
    }

    public static ValidationResult ValidateUser(User user)
    {
        var errors = new List<string>();

        if (user.Id <= 0)
            errors.Add("Ідентифікатор користувача має бути додатним.");
        if (string.IsNullOrWhiteSpace(user.Login))
            errors.Add("Логін обов'язковий.");
        if (user.Login.Length > 40)
            errors.Add("Логін не може бути довшим за 40 символів.");
        if (string.IsNullOrWhiteSpace(user.DisplayName))
            errors.Add("Вкажіть ім'я користувача.");
        if (user.Role is not ("Оператор" or "Адміністратор"))
            errors.Add("Невідома роль користувача.");

        return new ValidationResult(errors.Count == 0, errors);
    }

    public static bool IsValidPeriod(DateTime from, DateTime to) =>
        from.Date <= to.Date;

    public static bool IsValidMoney(double amount) =>
        !double.IsNaN(amount) &&
        !double.IsInfinity(amount) &&
        amount >= 0;

    public static bool IsValidHours(int hours) =>
        hours is >= 1 and <= 720;

    public static string NormalizeClientName(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        return string.Join(" ",
            value.Trim().Split(' ',
                StringSplitOptions.RemoveEmptyEntries));
    }

    public static string NormalizeModelName(string value) =>
        NormalizeClientName(value);

    public static bool IsDuplicateModel(
        string name, string manufacturer,
        IEnumerable<BikeModel> models, int? excludingCode = null)
    {
        return models.Any(model =>
            model.Code != excludingCode &&
            model.Name.Equals(name.Trim(),
                StringComparison.OrdinalIgnoreCase) &&
            model.Manufacturer.Equals(manufacturer.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }

    public static bool IsDuplicateLogin(
        string login, IEnumerable<User> users, int? excludingId = null)
    {
        return users.Any(user =>
            user.Id != excludingId &&
            user.Login.Equals(login.Trim(),
                StringComparison.OrdinalIgnoreCase));
    }
}

public sealed record ValidationResult(
    bool IsValid,
    IReadOnlyList<string> Errors)
{
    public string GetErrorText() =>
        string.Join(Environment.NewLine, Errors);

    public void ThrowIfInvalid()
    {
        if (!IsValid)
            throw new ArgumentException(GetErrorText());
    }
}
