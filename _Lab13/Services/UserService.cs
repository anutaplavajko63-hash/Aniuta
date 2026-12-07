using Lab21_ProkatVelosypediv.Models;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>Керування користувачами інформаційної системи прокату.</summary>
public sealed class UserService
{
    private readonly JsonStorage _storage;
    private readonly List<User> _users;
    private int _nextId;

    public UserService(JsonStorage storage)
    {
        _storage = storage;
        _users = storage.Load<User>("users.json");
        _nextId = _users.Count == 0 ? 1 : _users.Max(x => x.Id) + 1;
        if (_users.Count == 0)
        {
            _users.Add(new User
            {
                Id = _nextId++, Login = "operator",
                DisplayName = "Оператор прокату", Role = "Оператор", IsActive = true
            });
            Save();
        }
    }

    public IReadOnlyList<User> All => _users.OrderBy(x => x.Id).ToList().AsReadOnly();
    public IEnumerable<User> Active => _users.Where(x => x.IsActive).OrderBy(x => x.DisplayName);
    public User? Find(int id) => _users.FirstOrDefault(x => x.Id == id);
    public User? FindByLogin(string login) => _users.FirstOrDefault(x =>
        x.Login.Equals(login.Trim(), StringComparison.OrdinalIgnoreCase));

    public User Add(string login, string displayName, string role)
    {
        var user = new User
        {
            Id = _nextId, Login = login.Trim(), DisplayName = displayName.Trim(),
            Role = role.Trim(), IsActive = true
        };
        ValidationService.ValidateUser(user).ThrowIfInvalid();
        if (ValidationService.IsDuplicateLogin(login, _users))
            throw new ArgumentException("Користувач із таким логіном уже існує.");
        _nextId++;
        _users.Add(user);
        Save();
        return user;
    }

    public bool Update(int id, string displayName, string role)
    {
        User? user = Find(id);
        if (user is null) return false;
        User candidate = user.Clone();
        candidate.DisplayName = displayName.Trim();
        candidate.Role = role.Trim();
        ValidationService.ValidateUser(candidate).ThrowIfInvalid();
        user.DisplayName = candidate.DisplayName;
        user.Role = candidate.Role;
        Save();
        return true;
    }

    public bool SetActive(int id, bool active)
    {
        User? user = Find(id);
        if (user is null) return false;
        user.IsActive = active;
        Save();
        return true;
    }

    public bool Remove(int id)
    {
        User? user = Find(id);
        if (user is null || user.Login.Equals("operator", StringComparison.OrdinalIgnoreCase))
            return false;
        _users.Remove(user);
        Save();
        return true;
    }

    public void Save() => _storage.Save("users.json", _users);
}
