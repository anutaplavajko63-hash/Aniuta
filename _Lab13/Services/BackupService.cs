using System.Text.Json;
using Lab21_ProkatVelosypediv.Models;

namespace Lab21_ProkatVelosypediv.Services;

/// <summary>
/// Резервне копіювання та відновлення JSON-файлів даних.
/// </summary>
public sealed class BackupService
{
    private readonly JsonStorage _storage;
    private readonly string _backupDirectory;

    public BackupService(JsonStorage storage, string? backupDirectory = null)
    {
        _storage = storage;
        _backupDirectory = backupDirectory ??
            Path.Combine(_storage.DataDirectory, "Backups");
        Directory.CreateDirectory(_backupDirectory);
    }

    public string CreateBackup()
    {
        string name = "backup-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
        string destination = Path.Combine(_backupDirectory, name);
        Directory.CreateDirectory(destination);

        CopyIfExists("models.json", destination);
        CopyIfExists("rentals.json", destination);
        CopyIfExists("users.json", destination);

        File.WriteAllText(
            Path.Combine(destination, "backup-info.txt"),
            "Резервна копія лабораторної №21" + Environment.NewLine +
            "Створено: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss"));

        return destination;
    }

    public IReadOnlyList<string> ListBackups()
    {
        if (!Directory.Exists(_backupDirectory))
            return Array.Empty<string>();

        return Directory.GetDirectories(_backupDirectory)
            .OrderByDescending(x => x)
            .ToList();
    }

    public bool RestoreBackup(string backupPath)
    {
        if (string.IsNullOrWhiteSpace(backupPath) ||
            !Directory.Exists(backupPath))
            return false;

        string fullBackup = Path.GetFullPath(backupPath);
        string fullRoot = Path.GetFullPath(_backupDirectory);

        if (!fullBackup.StartsWith(fullRoot,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "Можна відновити лише копію з каталогу Backups.");

        RestoreIfExists(fullBackup, "models.json");
        RestoreIfExists(fullBackup, "rentals.json");
        RestoreIfExists(fullBackup, "users.json");
        return true;
    }

    public bool DeleteBackup(string backupPath)
    {
        if (string.IsNullOrWhiteSpace(backupPath) ||
            !Directory.Exists(backupPath))
            return false;

        string fullBackup = Path.GetFullPath(backupPath);
        string fullRoot = Path.GetFullPath(_backupDirectory);

        if (!fullBackup.StartsWith(fullRoot,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                "Не можна видаляти каталог поза Backups.");

        Directory.Delete(fullBackup, true);
        return true;
    }

    public string ExportSnapshot(string destinationFile)
    {
        var snapshot = new
        {
            CreatedAt = DateTime.Now,
            Models = Read<BikeModel>("models.json"),
            Rentals = Read<Rental>("rentals.json"),
            Users = Read<User>("users.json")
        };

        string json = JsonSerializer.Serialize(snapshot,
            new JsonSerializerOptions { WriteIndented = true });
        string fullPath = Path.GetFullPath(destinationFile);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, json);
        return fullPath;
    }

    private List<T> Read<T>(string fileName)
    {
        string path = _storage.GetPath(fileName);
        if (!File.Exists(path))
            return new List<T>();

        try
        {
            return JsonSerializer.Deserialize<List<T>>(
                       File.ReadAllText(path)) ?? new List<T>();
        }
        catch (JsonException)
        {
            return new List<T>();
        }
    }

    private void CopyIfExists(string fileName, string destination)
    {
        string source = _storage.GetPath(fileName);
        if (File.Exists(source))
            File.Copy(source, Path.Combine(destination, fileName), true);
    }

    private void RestoreIfExists(string sourceDirectory, string fileName)
    {
        string source = Path.Combine(sourceDirectory, fileName);
        if (!File.Exists(source))
            return;

        string destination = _storage.GetPath(fileName);
        string temporary = destination + ".restore";
        File.Copy(source, temporary, true);
        File.Copy(temporary, destination, true);
        File.Delete(temporary);
    }
}
