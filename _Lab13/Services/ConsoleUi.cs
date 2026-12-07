using System.Globalization;
using Lab21_ProkatVelosypediv.Models;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>
/// Допоміжні методи консолі: меню, введення та форматування таблиць.
/// </summary>
public static class ConsoleUi
{
    public static void Header(string title)
    {
        Console.Clear();
        Console.WriteLine(new string('=', 76));
        Console.WriteLine(Center(title, 76));
        Console.WriteLine(new string('=', 76));
        Console.WriteLine();
    }

    public static string Center(string value, int width)
    {
        if (value.Length >= width)
            return value;
        int left = (width - value.Length) / 2;
        return new string(' ', left) + value;
    }

    public static void Pause()
    {
        Console.WriteLine();
        Console.Write("Натисніть Enter, щоб продовжити...");
        Console.ReadLine();
    }

    public static string ReadText(string prompt, bool allowEmpty = false)
    {
        while (true)
        {
            Console.Write(prompt);
            string? value = Console.ReadLine();
            value ??= string.Empty;

            if (allowEmpty || !string.IsNullOrWhiteSpace(value))
                return value.Trim();

            Error("Поле не може бути порожнім.");
        }
    }

    public static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            Console.Write(prompt);
            string? raw = Console.ReadLine();
            if (int.TryParse(raw, out int value) && value >= min && value <= max)
                return value;

            Error($"Введіть ціле число від {min} до {max}.");
        }
    }

    public static double ReadDouble(string prompt, double min, double max)
    {
        while (true)
        {
            Console.Write(prompt);
            string raw = (Console.ReadLine() ?? "").Trim()
                .Replace(',', '.');

            if (double.TryParse(raw, NumberStyles.Float,
                    CultureInfo.InvariantCulture, out double value) &&
                value >= min && value <= max)
                return value;

            Error($"Введіть число від {min} до {max}.");
        }
    }

    public static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            string raw = Console.ReadLine() ?? "";
            if (DateTime.TryParse(raw, CultureInfo.CurrentCulture,
                    DateTimeStyles.AssumeLocal, out DateTime date))
                return date;

            if (DateTime.TryParseExact(raw, "dd.MM.yyyy HH:mm",
                    CultureInfo.InvariantCulture, DateTimeStyles.None,
                    out date))
                return date;

            Error("Формат дати: дд.мм.рррр гг:хх.");
        }
    }

    public static bool Confirm(string prompt)
    {
        Console.Write($"{prompt} (т/н): ");
        string answer = (Console.ReadLine() ?? "").Trim().ToLowerInvariant();
        return answer is "т" or "так" or "y" or "yes";
    }

    public static void Error(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Помилка: " + message);
        Console.ResetColor();
    }

    public static void Success(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    public static void PrintModels(IEnumerable<BikeModel> models)
    {
        Console.WriteLine("Код  | Назва                    | Виробник          | Категорія");
        Console.WriteLine(new string('-', 72));
        foreach (BikeModel model in models)
            Console.WriteLine($"{model.Code,-4} | {Cut(model.Name, 24),-24} | " +
                              $"{Cut(model.Manufacturer, 17),-17} | " +
                              $"{Cut(model.Category, 14)}");
    }

    public static void PrintRentals(IEnumerable<Rental> rentals,
        ModelService models)
    {
        Console.WriteLine("№    | Модель              | Клієнт             | Дата              | Год | Сума | Повернено");
        Console.WriteLine(new string('-', 100));
        foreach (Rental rental in rentals)
        {
            string model = models.Find(rental.BikeModelCode)?.Name ?? "Невідома";
            Console.WriteLine(
                $"{rental.Number,-4} | {Cut(model, 19),-19} | " +
                $"{Cut(rental.Client, 18),-18} | " +
                $"{rental.IssuedAt:dd.MM.yyyy HH:mm} | " +
                $"{rental.Hours,3} | {rental.RentalCost,6:0.00} | " +
                $"{(rental.IsReturned ? "Так" : "Ні")}");
        }
    }

    public static string Cut(string value, int max) =>
        value.Length <= max ? value : value[..(max - 1)] + "…";
}
