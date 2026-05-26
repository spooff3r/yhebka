// Файл: FinanceTracker/Core/Models/TransactionDisplayExtensions.cs
namespace FinanceTracker.Core.Models;

/// <summary>
/// Методы для человекочитаемого русского отображения перечислений.
/// </summary>
public static class TransactionDisplayExtensions
{
    /// <summary>
    /// Возвращает русское название категории для таблиц и отчётов.
    /// </summary>
    /// <param name="category">Категория операции.</param>
    /// <returns>Название категории.</returns>
    public static string ToRussianName(this TransactionCategory category)
    {
        return category switch
        {
            TransactionCategory.Еда => "Еда",
            TransactionCategory.Транспорт => "Транспорт",
            TransactionCategory.Развлечения => "Развлечения",
            TransactionCategory.Зарплата => "Зарплата",
            TransactionCategory.Образование => "Образование",
            TransactionCategory.Здоровье => "Здоровье",
            TransactionCategory.КоммунальныеУслуги => "Коммунальные услуги",
            TransactionCategory.Другое => "Другое",
            _ => "Неизвестно"
        };
    }

    /// <summary>
    /// Возвращает русское название типа операции.
    /// </summary>
    /// <param name="type">Тип операции.</param>
    /// <returns>Название типа.</returns>
    public static string ToRussianName(this TransactionType type)
    {
        return type switch
        {
            TransactionType.Доход => "Доход",
            TransactionType.Расход => "Расход",
            _ => "Неизвестно"
        };
    }
}
