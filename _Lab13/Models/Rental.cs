namespace Lab21_ProkatVelosypediv.Models;

/// <summary>
/// Запис про видачу велосипеда клієнту.
/// Поля відповідають умові лабораторної роботи №21.
/// </summary>
public sealed class Rental
{
    public int Number { get; set; }
    public int BikeModelCode { get; set; }
    public string Client { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public int Hours { get; set; }
    public double HourlyRate { get; set; }
    public double Deposit { get; set; }
    public bool IsReturned { get; set; }

    public double RentalCost => Hours * HourlyRate;
    public double TotalReceived => RentalCost + Deposit;

    public Rental Clone() => new()
    {
        Number = Number,
        BikeModelCode = BikeModelCode,
        Client = Client,
        IssuedAt = IssuedAt,
        Hours = Hours,
        HourlyRate = HourlyRate,
        Deposit = Deposit,
        IsReturned = IsReturned
    };
}
