// Файл: FinanceTracker/Core/Interfaces/IDataStorage.cs
using FinanceTracker.Core.Models;

namespace FinanceTracker.Core.Interfaces;

/// <summary>
/// Контракт модуля хранения данных. Позволяет подменять реализацию без изменения бизнес-логики.
/// </summary>
public interface IDataStorage
{
    /// <summary>
    /// Сохраняет коллекцию транзакций.
    /// </summary>
    /// <param name="transactions">Коллекция транзакций для сохранения.</param>
    void Save(IReadOnlyCollection<Transaction> transactions);

    /// <summary>
    /// Загружает ранее сохранённые транзакции.
    /// </summary>
    /// <returns>Список транзакций.</returns>
    List<Transaction> Load();
}
