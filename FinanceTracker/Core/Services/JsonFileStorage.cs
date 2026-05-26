// Файл: FinanceTracker/Core/Services/JsonFileStorage.cs
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Encodings.Web;
using FinanceTracker.Core.Exceptions;
using FinanceTracker.Core.Interfaces;
using FinanceTracker.Core.Models;

namespace FinanceTracker.Core.Services;

/// <summary>
/// JSON-реализация хранилища транзакций.
/// </summary>
public sealed class JsonFileStorage : IDataStorage
{
    private readonly string filePath;
    private readonly JsonSerializerOptions serializerOptions = new()
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true
    };

    /// <summary>
    /// Создаёт файловое хранилище.
    /// </summary>
    /// <param name="filePath">Путь к JSON-файлу.</param>
    public JsonFileStorage(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Путь к файлу не может быть пустым.", nameof(filePath));
        }

        this.filePath = filePath;
        serializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: true));
    }

    /// <summary>
    /// Сохраняет транзакции в JSON-файл.
    /// </summary>
    /// <param name="transactions">Коллекция транзакций.</param>
    public void Save(IReadOnlyCollection<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var json = JsonSerializer.Serialize(transactions, serializerOptions);
        File.WriteAllText(filePath, json);
    }

    /// <summary>
    /// Загружает транзакции из JSON-файла.
    /// </summary>
    /// <returns>Список транзакций.</returns>
    public List<Transaction> Load()
    {
        if (!File.Exists(filePath))
        {
            return new List<Transaction>();
        }

        try
        {
            var json = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new List<Transaction>();
            }

            return JsonSerializer.Deserialize<List<Transaction>>(json, serializerOptions) ?? new List<Transaction>();
        }
        catch (JsonException ex)
        {
            throw new FinanceTrackerException("Файл операций повреждён или имеет неверный формат JSON.", ex);
        }
    }
}
