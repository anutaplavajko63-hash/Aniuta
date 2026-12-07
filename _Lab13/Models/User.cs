namespace Lab21_ProkatVelosypediv.Models;

/// <summary>
/// Користувач системи прокату.
/// Роль потрібна для розмежування адміністратора та оператора.
/// </summary>
public sealed class User
{
    public int Id { get; set; }
    public string Login { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Role { get; set; } = "Оператор";
    public bool IsActive { get; set; } = true;

    public User Clone() => new()
    {
        Id = Id,
        Login = Login,
        DisplayName = DisplayName,
        Role = Role,
        IsActive = IsActive
    };
}
