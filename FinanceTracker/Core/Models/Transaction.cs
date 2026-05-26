// Файл: FinanceTracker/Core/Models/Transaction.cs
using System.Text.Json.Serialization;

namespace FinanceTracker.Core.Models;

/// <summary>
/// Категория финансовой операции.
/// </summary>
public enum TransactionCategory
{
    /// <summary>Продукты и кафе.</summary>
    Еда = 1,

    /// <summary>Транспорт и поездки.</summary>
    Транспорт = 2,

    /// <summary>Развлечения и досуг.</summary>
    Развлечения = 3,

    /// <summary>Заработная плата.</summary>
    Зарплата = 4,

    /// <summary>Образование и книги.</summary>
    Образование = 5,

    /// <summary>Здоровье и лекарства.</summary>
    Здоровье = 6,

    /// <summary>Коммунальные платежи и связь.</summary>
    КоммунальныеУслуги = 7,

    /// <summary>Подарки и прочие расходы.</summary>
    Другое = 8
}

/// <summary>
/// Тип финансовой операции.
/// </summary>
public enum TransactionType
{
    /// <summary>Доход.</summary>
    Доход = 1,

    /// <summary>Расход.</summary>
    Расход = 2
}

/// <summary>
/// Описывает одну финансовую операцию пользователя.
/// </summary>
public sealed class Transaction
{
    /// <summary>
    /// Уникальный идентификатор операции.
    /// </summary>
    [JsonPropertyName("Идентификатор")]
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Дата операции.
    /// </summary>
    [JsonPropertyName("Дата")]
    public DateTime Date { get; set; } = DateTime.Today;

    /// <summary>
    /// Сумма операции. Хранится положительным числом, знак определяется типом операции.
    /// </summary>
    [JsonPropertyName("Сумма")]
    public decimal Amount { get; set; }

    /// <summary>
    /// Категория операции.
    /// </summary>
    [JsonPropertyName("Категория")]
    public TransactionCategory Category { get; set; }

    /// <summary>
    /// Тип операции: доход или расход.
    /// </summary>
    [JsonPropertyName("Тип")]
    public TransactionType Type { get; set; }

    /// <summary>
    /// Комментарий пользователя.
    /// </summary>
    [JsonPropertyName("Описание")]
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Создаёт копию транзакции, чтобы внешние модули не меняли внутреннее состояние менеджера напрямую.
    /// </summary>
    /// <returns>Копия финансовой операции.</returns>
    public Transaction Clone()
    {
        return new Transaction
        {
            Id = Id,
            Date = Date,
            Amount = Amount,
            Category = Category,
            Type = Type,
            Description = Description
        };
    }
}
