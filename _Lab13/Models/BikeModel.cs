namespace Lab21_ProkatVelosypediv.Models;

/// <summary>
/// Довідниковий запис моделі велосипеда.
/// Код моделі використовується у видачах замість дублювання назви.
/// </summary>
public sealed class BikeModel
{
    public int Code { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public int ModelYear { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public BikeModel Clone() => new()
    {
        Code = Code,
        Name = Name,
        Manufacturer = Manufacturer,
        Category = Category,
        ModelYear = ModelYear,
        Description = Description,
        IsActive = IsActive
    };

    public override string ToString() =>
        $"{Code,4} | {Name,-24} | {Manufacturer,-18} | {Category,-12} | {(IsActive ? "активна" : "неактивна")}";
}
