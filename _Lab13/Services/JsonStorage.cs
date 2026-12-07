using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>
/// Просте файлове сховище JSON.
/// Дані зберігаються окремо для моделей, видач та користувачів.
/// </summary>
public sealed class JsonStorage
{
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public JsonStorage(string? directory = null)
    {
        DataDirectory = directory ??
            Path.Combine(AppContext.BaseDirectory, "Data");
        Directory.CreateDirectory(DataDirectory);
    }

    public string DataDirectory { get; }

    public string GetPath(string fileName) =>
        Path.Combine(DataDirectory, fileName);

    public List<T> Load<T>(string fileName)
    {
        string path = GetPath(fileName);
        if (!File.Exists(path))
            return new List<T>();

        try
        {
            string json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<List<T>>(json, _options)
                   ?? new List<T>();
        }
        catch (JsonException)
        {
            string backup = path + ".broken-" +
                            DateTime.Now.ToString("yyyyMMdd-HHmmss");
            File.Copy(path, backup, true);
            return new List<T>();
        }
        catch (IOException)
        {
            return new List<T>();
        }
    }

    public void Save<T>(string fileName, IEnumerable<T> items)
    {
        string path = GetPath(fileName);
        string temporaryPath = path + ".tmp";
        string json = JsonSerializer.Serialize(items, _options);
        File.WriteAllText(temporaryPath, json);

        // Replace the destination only after the complete temporary file is written.
        File.Move(temporaryPath, path, true);
    }

    public void EnsureSeedFile<T>(string fileName, IEnumerable<T> seed)
    {
        if (!File.Exists(GetPath(fileName)))
            Save(fileName, seed);
    }
}
