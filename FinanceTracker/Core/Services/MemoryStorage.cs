// Файл: FinanceTracker/Core/Services/MemoryStorage.cs
using FinanceTracker.Core.Interfaces;
using FinanceTracker.Core.Models;

namespace FinanceTracker.Core.Services;

/// <summary>
/// Хранилище в оперативной памяти. Удобно для тестов, демонстрации интеграции и запуска без файлов.
/// </summary>
public sealed class MemoryStorage : IDataStorage
{
    private List<Transaction> transactions = new();

    /// <summary>
    /// Сохраняет транзакции в память процесса.
    /// </summary>
    /// <param name="transactions">Коллекция транзакций.</param>
    public void Save(IReadOnlyCollection<Transaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        this.transactions = transactions.Select(transaction => transaction.Clone()).ToList();
    }

    /// <summary>
    /// Возвращает сохранённые в памяти транзакции.
    /// </summary>
    /// <returns>Список транзакций.</returns>
    public List<Transaction> Load()
    {
        return transactions.Select(transaction => transaction.Clone()).ToList();
    }
}
