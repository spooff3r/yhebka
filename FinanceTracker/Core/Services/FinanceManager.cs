// Файл: FinanceTracker/Core/Services/FinanceManager.cs
using System.Globalization;
using System.Text;
using FinanceTracker.Core.Exceptions;
using FinanceTracker.Core.Interfaces;
using FinanceTracker.Core.Models;

namespace FinanceTracker.Core.Services;

/// <summary>
/// Центральный модуль бизнес-логики персонального финансового трекера.
/// </summary>
public sealed class FinanceManager
{
    private readonly IDataStorage storage;
    private readonly List<Transaction> transactions;

    /// <summary>
    /// Создаёт менеджер финансов и загружает данные из подключённого хранилища.
    /// </summary>
    /// <param name="storage">Модуль хранения данных.</param>
    public FinanceManager(IDataStorage storage)
    {
        this.storage = storage ?? throw new ArgumentNullException(nameof(storage));
        transactions = this.storage.Load()
            .Where(transaction => transaction is not null)
            .Select(NormalizeTransaction)
            .OrderByDescending(transaction => transaction.Date)
            .ToList();
    }

    /// <summary>
    /// Добавляет новую финансовую операцию.
    /// </summary>
    /// <param name="transaction">Операция для добавления.</param>
    /// <returns>Добавленная операция с заполненным идентификатором.</returns>
    public Transaction AddTransaction(Transaction transaction)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        var normalized = NormalizeTransaction(transaction);
        if (normalized.Id == Guid.Empty)
        {
            normalized.Id = Guid.NewGuid();
        }

        transactions.Add(normalized);
        SortAndSave();
        return normalized.Clone();
    }

    /// <summary>
    /// Удаляет операцию по идентификатору.
    /// </summary>
    /// <param name="id">Идентификатор операции.</param>
    public void DeleteTransaction(Guid id)
    {
        var index = transactions.FindIndex(transaction => transaction.Id == id);
        if (index < 0)
        {
            throw new TransactionNotFoundException(id);
        }

        transactions.RemoveAt(index);
        SortAndSave();
    }

    /// <summary>
    /// Редактирует существующую операцию.
    /// </summary>
    /// <param name="id">Идентификатор операции.</param>
    /// <param name="updatedTransaction">Новые данные операции.</param>
    /// <returns>Обновлённая операция.</returns>
    public Transaction EditTransaction(Guid id, Transaction updatedTransaction)
    {
        ArgumentNullException.ThrowIfNull(updatedTransaction);

        var index = transactions.FindIndex(transaction => transaction.Id == id);
        if (index < 0)
        {
            throw new TransactionNotFoundException(id);
        }

        var normalized = NormalizeTransaction(updatedTransaction);
        normalized.Id = id;
        transactions[index] = normalized;
        SortAndSave();
        return normalized.Clone();
    }

    /// <summary>
    /// Возвращает все операции пользователя.
    /// </summary>
    /// <returns>Список операций.</returns>
    public IReadOnlyList<Transaction> GetAllTransactions()
    {
        return transactions.Select(transaction => transaction.Clone()).ToList();
    }

    /// <summary>
    /// Рассчитывает общий баланс: доходы минус расходы.
    /// </summary>
    /// <returns>Текущий баланс.</returns>
    public decimal CalculateBalance()
    {
        return transactions.Sum(GetSignedAmount);
    }

    /// <summary>
    /// Рассчитывает доходы за всё время.
    /// </summary>
    /// <returns>Сумма доходов.</returns>
    public decimal CalculateTotalIncome()
    {
        return transactions
            .Where(transaction => transaction.Type == TransactionType.Доход)
            .Sum(transaction => transaction.Amount);
    }

    /// <summary>
    /// Рассчитывает расходы за всё время.
    /// </summary>
    /// <returns>Сумма расходов.</returns>
    public decimal CalculateTotalExpenses()
    {
        return transactions
            .Where(transaction => transaction.Type == TransactionType.Расход)
            .Sum(transaction => transaction.Amount);
    }

    /// <summary>
    /// Рассчитывает баланс за неделю, в которую входит указанная дата.
    /// </summary>
    /// <param name="date">Дата внутри недели.</param>
    /// <returns>Баланс недели.</returns>
    public decimal CalculateWeeklyBalance(DateTime date)
    {
        /*
         Учебный блок по ПК 2.3-2.4: в первой версии здесь была логическая ошибка:
         старт недели вычислялся как date.AddDays(-(int)date.DayOfWeek), из-за чего воскресенье
         считалось первым днём недели и операции понедельника могли выпадать из отчёта.
         Отладка: поставлена точка останова на расчёт startOfWeek, выполнен Step Over,
         затем через Watch проверены date.DayOfWeek, startOfWeek и endOfWeek.
         Исправление: применена формула с CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek.
        */
        var firstDay = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        var offset = (7 + (date.DayOfWeek - firstDay)) % 7;
        var startOfWeek = date.Date.AddDays(-offset);
        var endOfWeek = startOfWeek.AddDays(7).AddTicks(-1);

        return GetReport(startOfWeek, endOfWeek).Balance;
    }

    /// <summary>
    /// Возвращает расходы, сгруппированные по категориям.
    /// </summary>
    /// <returns>Словарь "категория - сумма расходов".</returns>
    public IReadOnlyDictionary<TransactionCategory, decimal> GetExpensesByCategory()
    {
        return transactions
            .Where(transaction => transaction.Type == TransactionType.Расход)
            .GroupBy(transaction => transaction.Category)
            .ToDictionary(group => group.Key, group => group.Sum(transaction => transaction.Amount));
    }

    /// <summary>
    /// Фильтрует операции по категории.
    /// </summary>
    /// <param name="category">Категория операций.</param>
    /// <returns>Список операций выбранной категории.</returns>
    public IReadOnlyList<Transaction> GetTransactionsByCategory(TransactionCategory category)
    {
        return transactions
            .Where(transaction => transaction.Category == category)
            .Select(transaction => transaction.Clone())
            .ToList();
    }

    /// <summary>
    /// Формирует отчёт за период.
    /// </summary>
    /// <param name="from">Дата начала периода включительно.</param>
    /// <param name="to">Дата окончания периода включительно.</param>
    /// <returns>Финансовый отчёт.</returns>
    public FinancialReport GetReport(DateTime from, DateTime to)
    {
        if (from.Date > to.Date)
        {
            throw new ArgumentException("Дата начала периода не может быть позже даты окончания.");
        }

        var selected = transactions
            .Where(transaction => transaction.Date.Date >= from.Date && transaction.Date.Date <= to.Date)
            .OrderBy(transaction => transaction.Date)
            .Select(transaction => transaction.Clone())
            .ToList();

        var income = selected
            .Where(transaction => transaction.Type == TransactionType.Доход)
            .Sum(transaction => transaction.Amount);

        var expenses = selected
            .Where(transaction => transaction.Type == TransactionType.Расход)
            .Sum(transaction => transaction.Amount);

        return new FinancialReport(from.Date, to.Date, selected, income, expenses);
    }

    /// <summary>
    /// Генерирует ASCII-гистограмму расходов по категориям.
    /// </summary>
    /// <param name="width">Максимальная ширина полосы.</param>
    /// <returns>Строки гистограммы.</returns>
    public IReadOnlyList<HistogramRow> GenerateExpenseHistogram(int width = 30)
    {
        if (width < 5)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Ширина гистограммы должна быть не меньше 5.");
        }

        var expenses = GetExpensesByCategory();
        if (expenses.Count == 0)
        {
            return Array.Empty<HistogramRow>();
        }

        var max = expenses.Values.Max();
        return expenses
            .OrderByDescending(pair => pair.Value)
            .Select(pair =>
            {
                var barLength = max == 0 ? 0 : Math.Max(1, (int)Math.Round(pair.Value / max * width));
                return new HistogramRow(pair.Key, pair.Value, new string('#', barLength));
            })
            .ToList();
    }

    /// <summary>
    /// Экспортирует отчёт за период в текстовый файл.
    /// </summary>
    /// <param name="from">Дата начала периода.</param>
    /// <param name="to">Дата окончания периода.</param>
    /// <param name="filePath">Путь к выходному файлу.</param>
    /// <returns>Путь к созданному файлу.</returns>
    public string ExportReport(DateTime from, DateTime to, string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("Путь для экспорта не может быть пустым.", nameof(filePath));
        }

        var report = GetReport(from, to);
        var builder = new StringBuilder();
        builder.AppendLine("Персональный финансовый трекер: отчёт");
        builder.AppendLine($"Период: {report.From:dd.MM.yyyy} - {report.To:dd.MM.yyyy}");
        builder.AppendLine(new string('-', 72));

        foreach (var transaction in report.Transactions)
        {
            var sign = transaction.Type == TransactionType.Доход ? "+" : "-";
            builder.AppendLine($"{transaction.Date:dd.MM.yyyy} | {transaction.Category.ToRussianName(),-18} | {sign}{transaction.Amount,10:N2} | {transaction.Description}");
        }

        builder.AppendLine(new string('-', 72));
        builder.AppendLine($"Доходы:  {report.TotalIncome:N2}");
        builder.AppendLine($"Расходы: {report.TotalExpenses:N2}");
        builder.AppendLine($"Баланс:  {report.Balance:N2}");
        builder.AppendLine();
        builder.AppendLine("ASCII-гистограмма расходов:");

        foreach (var row in GenerateExpenseHistogram())
        {
            builder.AppendLine($"{row.Category.ToRussianName(),-18} | {row.Bar} {row.Amount:N2}");
        }

        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(filePath, builder.ToString());
        return filePath;
    }

    private static Transaction NormalizeTransaction(Transaction transaction)
    {
        if (transaction.Amount <= 0)
        {
            throw new FinanceTrackerException("Сумма операции должна быть больше нуля.");
        }

        if (!Enum.IsDefined(typeof(TransactionCategory), transaction.Category))
        {
            throw new FinanceTrackerException("Указана неизвестная категория операции.");
        }

        if (!Enum.IsDefined(typeof(TransactionType), transaction.Type))
        {
            throw new FinanceTrackerException("Указан неизвестный тип операции.");
        }

        return new Transaction
        {
            Id = transaction.Id == Guid.Empty ? Guid.NewGuid() : transaction.Id,
            Date = transaction.Date == default ? DateTime.Today : transaction.Date.Date,
            Amount = Math.Round(transaction.Amount, 2, MidpointRounding.AwayFromZero),
            Category = transaction.Category,
            Type = transaction.Type,
            Description = transaction.Description?.Trim() ?? string.Empty
        };
    }

    private static decimal GetSignedAmount(Transaction transaction)
    {
        return transaction.Type == TransactionType.Доход ? transaction.Amount : -transaction.Amount;
    }

    private void SortAndSave()
    {
        transactions.Sort((left, right) => right.Date.CompareTo(left.Date));
        storage.Save(transactions);
    }
}

/// <summary>
/// Итоговый отчёт за период.
/// </summary>
/// <param name="From">Дата начала периода.</param>
/// <param name="To">Дата окончания периода.</param>
/// <param name="Transactions">Операции периода.</param>
/// <param name="TotalIncome">Сумма доходов.</param>
/// <param name="TotalExpenses">Сумма расходов.</param>
public sealed record FinancialReport(
    DateTime From,
    DateTime To,
    IReadOnlyList<Transaction> Transactions,
    decimal TotalIncome,
    decimal TotalExpenses)
{
    /// <summary>
    /// Баланс периода.
    /// </summary>
    public decimal Balance => TotalIncome - TotalExpenses;
}

/// <summary>
/// Строка ASCII-гистограммы.
/// </summary>
/// <param name="Category">Категория расходов.</param>
/// <param name="Amount">Сумма расходов.</param>
/// <param name="Bar">Горизонтальная полоса.</param>
public sealed record HistogramRow(TransactionCategory Category, decimal Amount, string Bar);
