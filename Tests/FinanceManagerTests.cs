// Файл: Tests/FinanceManagerTests.cs
using FinanceTracker.Core.Models;
using FinanceTracker.Core.Services;

namespace FinanceTracker.Tests;

/// <summary>
/// Unit-тесты бизнес-логики FinanceManager.
/// </summary>
public sealed class FinanceManagerTests
{
    /// <summary>
    /// Проверяет, что добавленная транзакция попадает в список операций.
    /// </summary>
    [Fact]
    public void ДобавлениеОперации_ДолжноСохранитьОперацию()
    {
        var manager = new FinanceManager(new MemoryStorage());
        var transaction = CreateTransaction(1000, TransactionCategory.Зарплата, TransactionType.Доход);

        var added = manager.AddTransaction(transaction);

        var all = manager.GetAllTransactions();
        Assert.Single(all);
        Assert.Equal(added.Id, all[0].Id);
        Assert.Equal(1000, all[0].Amount);
    }

    /// <summary>
    /// Проверяет расчёт баланса как разницу доходов и расходов.
    /// </summary>
    [Fact]
    public void РасчетБаланса_ДолженВернутьДоходыМинусРасходы()
    {
        var manager = new FinanceManager(new MemoryStorage());
        manager.AddTransaction(CreateTransaction(5000, TransactionCategory.Зарплата, TransactionType.Доход));
        manager.AddTransaction(CreateTransaction(1250, TransactionCategory.Еда, TransactionType.Расход));
        manager.AddTransaction(CreateTransaction(750, TransactionCategory.Транспорт, TransactionType.Расход));

        var balance = manager.CalculateBalance();

        Assert.Equal(3000, balance);
    }

    /// <summary>
    /// Проверяет фильтрацию транзакций по категории.
    /// </summary>
    [Fact]
    public void ФильтрацияПоКатегории_ДолжнаВернутьТолькоВыбраннуюКатегорию()
    {
        var manager = new FinanceManager(new MemoryStorage());
        manager.AddTransaction(CreateTransaction(800, TransactionCategory.Еда, TransactionType.Расход));
        manager.AddTransaction(CreateTransaction(300, TransactionCategory.Транспорт, TransactionType.Расход));
        manager.AddTransaction(CreateTransaction(1200, TransactionCategory.Еда, TransactionType.Расход));

        var foodTransactions = manager.GetTransactionsByCategory(TransactionCategory.Еда);

        Assert.Equal(2, foodTransactions.Count);
        Assert.All(foodTransactions, transaction => Assert.Equal(TransactionCategory.Еда, transaction.Category));
    }

    /// <summary>
    /// Проверяет построение гистограммы расходов по категориям.
    /// </summary>
    [Fact]
    public void ПостроениеГистограммы_ДолжноВернутьТолькоРасходы()
    {
        var manager = new FinanceManager(new MemoryStorage());
        manager.AddTransaction(CreateTransaction(1000, TransactionCategory.Зарплата, TransactionType.Доход));
        manager.AddTransaction(CreateTransaction(600, TransactionCategory.Еда, TransactionType.Расход));

        var histogram = manager.GenerateExpenseHistogram();

        Assert.Single(histogram);
        Assert.Equal(TransactionCategory.Еда, histogram[0].Category);
        Assert.Contains("#", histogram[0].Bar);
    }

    private static Transaction CreateTransaction(decimal amount, TransactionCategory category, TransactionType type)
    {
        return new Transaction
        {
            Amount = amount,
            Category = category,
            Type = type,
            Date = new DateTime(2026, 5, 26),
            Description = "Тестовая операция"
        };
    }
}
