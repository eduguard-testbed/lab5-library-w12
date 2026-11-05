using System.Text.Json;

namespace Library.Storage;

public class JsonRepository : IRepository
{
    private readonly string _filePath;
    private readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true
    };

    public JsonRepository(string filePath = "library_data.json")
    {
        _filePath = filePath;
    }

    public LibraryData Load()
    {
        if (!File.Exists(_filePath))
        {
            return new LibraryData();
        }

        try
        {
            string json = File.ReadAllText(_filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new LibraryData();
            }

            var data = JsonSerializer.Deserialize<LibraryData>(json, _options);
            return data ?? new LibraryData();
        }
        catch (JsonException ex)
        {
            // Якщо файл пошкоджений, не падаємо, а стартуємо з порожньої бази
            Console.WriteLine($"Попередження: не вдалося прочитати {_filePath} ({ex.Message}).");
            return new LibraryData();
        }
    }

    public void Save(LibraryData data)
    {
        string? dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string json = JsonSerializer.Serialize(data, _options);
        File.WriteAllText(_filePath, json);
    }
}
