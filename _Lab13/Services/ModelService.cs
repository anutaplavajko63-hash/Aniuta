using Lab21_ProkatVelosypediv.Models;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>
/// Операції з довідником моделей велосипедів.
/// </summary>
public sealed class ModelService
{
    private readonly List<BikeModel> _models;
    private readonly JsonStorage _storage;
    private int _nextCode;

    public ModelService(JsonStorage storage)
    {
        _storage = storage;
        _models = storage.Load<BikeModel>("models.json");
        _nextCode = _models.Count == 0 ? 1 : _models.Max(x => x.Code) + 1;
        if (_models.Count == 0)
        {
            Seed();
            Save();
        }
    }

    public IReadOnlyList<BikeModel> All => _models.AsReadOnly();

    public BikeModel? Find(int code) =>
        _models.FirstOrDefault(x => x.Code == code);

    public IEnumerable<BikeModel> Active() =>
        _models.Where(x => x.IsActive).OrderBy(x => x.Name);

    public BikeModel Add(string name, string manufacturer,
        string category, int year, string description)
    {
        ValidateName(name, "Назва");
        ValidateName(manufacturer, "Виробник");
        ValidateName(category, "Категорія");
        ValidateYear(year);
        if (ValidationService.IsDuplicateModel(name, manufacturer, _models))
            throw new ArgumentException("Така модель цього виробника вже існує.");

        var model = new BikeModel
        {
            Code = _nextCode++,
            Name = name.Trim(),
            Manufacturer = manufacturer.Trim(),
            Category = category.Trim(),
            ModelYear = year,
            Description = description.Trim(),
            IsActive = true
        };

        _models.Add(model);
        Save();
        return model;
    }

    public bool Update(int code, string name, string manufacturer,
        string category, int year, string description)
    {
        BikeModel? model = Find(code);
        if (model is null)
            return false;

        ValidateName(name, "Назва");
        ValidateName(manufacturer, "Виробник");
        ValidateName(category, "Категорія");
        ValidateYear(year);
        if (ValidationService.IsDuplicateModel(name, manufacturer, _models, code))
            throw new ArgumentException("Така модель цього виробника вже існує.");

        model.Name = name.Trim();
        model.Manufacturer = manufacturer.Trim();
        model.Category = category.Trim();
        model.ModelYear = year;
        model.Description = description.Trim();
        Save();
        return true;
    }

    public bool SetActive(int code, bool active)
    {
        BikeModel? model = Find(code);
        if (model is null)
            return false;

        model.IsActive = active;
        Save();
        return true;
    }

    public bool Remove(int code)
    {
        BikeModel? model = Find(code);
        if (model is null)
            return false;

        _models.Remove(model);
        Save();
        return true;
    }

    public void Save() => _storage.Save("models.json", _models);

    private static void ValidateName(string value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException($"Поле «{field}» не може бути порожнім.");
        if (value.Trim().Length > 80)
            throw new ArgumentException($"Поле «{field}» задовге.");
    }

    private static void ValidateYear(int year)
    {
        if (year < 1990 || year > DateTime.Now.Year + 1)
            throw new ArgumentOutOfRangeException(nameof(year),
                "Рік випуску має бути в допустимому діапазоні.");
    }

    private void Seed()
    {
        AddSeed("City 28", "Author", "Міський", 2023,
            "Комфортний велосипед для міста.");
        AddSeed("Mountain X", "Trek", "Гірський", 2024,
            "Універсальна гірська модель.");
        AddSeed("Road Pro", "Giant", "Шосейний", 2022,
            "Легкий велосипед для асфальту.");
        AddSeed("Kids 20", "Pride", "Дитячий", 2023,
            "Дитяча модель з колесами 20 дюймів.");
    }

    private void AddSeed(string name, string maker, string category,
        int year, string description)
    {
        _models.Add(new BikeModel
        {
            Code = _nextCode++,
            Name = name,
            Manufacturer = maker,
            Category = category,
            ModelYear = year,
            Description = description,
            IsActive = true
        });
    }
}
