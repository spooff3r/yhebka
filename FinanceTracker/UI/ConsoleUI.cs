// Файл: FinanceTracker/UI/ConsoleUI.cs
using FinanceTracker.Core.Exceptions;
using FinanceTracker.Core.Models;
using FinanceTracker.Core.Services;

namespace FinanceTracker.UI;

/// <summary>
/// Консольный интерфейс приложения: меню, ввод, цветной вывод, отчёты и диаграммы.
/// </summary>
public sealed class ConsoleUI
{
    private readonly FinanceManager manager;

    /// <summary>
    /// Создаёт консольный интерфейс.
    /// </summary>
    /// <param name="manager">Модуль бизнес-логики.</param>
    public ConsoleUI(FinanceManager manager)
    {
        this.manager = manager ?? throw new ArgumentNullException(nameof(manager));
    }

    /// <summary>
    /// Запускает главный цикл меню.
    /// </summary>
    public void Run()
    {
        var isRunning = true;

        while (isRunning)
        {
            DrawHeader();
            ShowDashboard();
            ShowMenu();

            var command = ReadRequiredString("Выберите действие: ");
            try
            {
                switch (command)
                {
                    case "1":
                        AddTransaction();
                        break;
                    case "2":
                        ShowTransactions();
                        break;
                    case "3":
                        EditTransaction();
                        break;
                    case "4":
                        DeleteTransaction();
                        break;
                    case "5":
                        ShowReport();
                        break;
                    case "6":
                        ShowHistogram();
                        break;
                    case "7":
                        ExportReport();
                        break;
                    case "0":
                        isRunning = false;
                        break;
                    default:
                        WriteWarning("Неизвестная команда. Попробуйте ещё раз.");
                        Pause();
                        break;
                }
            }
            catch (FinanceTrackerException ex)
            {
                WriteError(ex.Message);
                Pause();
            }
            catch (ArgumentException ex)
            {
                WriteError(ex.Message);
                Pause();
            }
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Работа завершена. Финансы под контролем.");
        Console.ResetColor();
    }

    /// <summary>
    /// Показывает простую анимацию загрузки.
    /// </summary>
    /// <param name="message">Текст анимации.</param>
    public void ShowLoadingAnimation(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            message = "Загрузка";
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.Write(message);
        for (var i = 0; i < 3; i++)
        {
            Thread.Sleep(250);
            Console.Write(".");
        }

        Console.WriteLine();
        Console.ResetColor();
        Thread.Sleep(250);
    }

    private static void DrawHeader()
    {
        if (!Console.IsOutputRedirected)
        {
            Console.Clear();
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("==============================================================");
        Console.WriteLine("        ПЕРСОНАЛЬНЫЙ ФИНАНСОВЫЙ ТРЕКЕР | АНАЛИТИКА ASCII      ");
        Console.WriteLine("==============================================================");
        Console.ResetColor();
    }

    private void ShowDashboard()
    {
        var balance = manager.CalculateBalance();
        var income = manager.CalculateTotalIncome();
        var expenses = manager.CalculateTotalExpenses();

        Console.Write("Баланс: ");
        WriteMoney(balance, balance >= 0 ? ConsoleColor.Green : ConsoleColor.Red);
        Console.Write(" | Доходы: ");
        WriteMoney(income, ConsoleColor.Green);
        Console.Write(" | Расходы: ");
        WriteMoney(expenses, ConsoleColor.Red);
        Console.WriteLine();
        DrawProgressBar(income, expenses);
        Console.WriteLine();
    }

    private static void ShowMenu()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("1 - Добавить операцию");
        Console.WriteLine("2 - Показать все операции");
        Console.WriteLine("3 - Редактировать операцию");
        Console.WriteLine("4 - Удалить операцию");
        Console.WriteLine("5 - Отчёт за период");
        Console.WriteLine("6 - ASCII-гистограмма расходов");
        Console.WriteLine("7 - Экспорт отчёта в текстовый файл");
        Console.WriteLine("0 - Выход");
        Console.ResetColor();
    }

    private void AddTransaction()
    {
        DrawHeader();
        Console.WriteLine("Добавление операции");
        var transaction = ReadTransactionData();
        var added = manager.AddTransaction(transaction);
        WriteSuccess($"Операция добавлена. Идентификатор: {added.Id}");
        Pause();
    }

    private void ShowTransactions()
    {
        DrawHeader();
        var transactions = manager.GetAllTransactions();
        PrintTransactions(transactions);
        Pause();
    }

    private void EditTransaction()
    {
        DrawHeader();
        PrintTransactions(manager.GetAllTransactions());
        var id = ReadGuid("Введите идентификатор операции для редактирования: ");
        var updated = ReadTransactionData();
        manager.EditTransaction(id, updated);
        WriteSuccess("Операция обновлена.");
        Pause();
    }

    private void DeleteTransaction()
    {
        DrawHeader();
        PrintTransactions(manager.GetAllTransactions());
        var id = ReadGuid("Введите идентификатор операции для удаления: ");
        manager.DeleteTransaction(id);
        WriteSuccess("Операция удалена.");
        Pause();
    }

    private void ShowReport()
    {
        DrawHeader();
        var from = ReadDate("Дата начала периода (дд.мм.гггг): ");
        var to = ReadDate("Дата окончания периода (дд.мм.гггг): ");
        var report = manager.GetReport(from, to);

        Console.WriteLine($"Отчёт за период {report.From:dd.MM.yyyy} - {report.To:dd.MM.yyyy}");
        PrintTransactions(report.Transactions);
        Console.WriteLine();
        Console.Write("Итого доходы: ");
        WriteMoney(report.TotalIncome, ConsoleColor.Green);
        Console.Write(" | Итого расходы: ");
        WriteMoney(report.TotalExpenses, ConsoleColor.Red);
        Console.Write(" | Баланс периода: ");
        WriteMoney(report.Balance, report.Balance >= 0 ? ConsoleColor.Green : ConsoleColor.Red);
        Console.WriteLine();

#if DEBUG
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine($"[ОТЛАДКА] Найдено операций в отчёте: {report.Transactions.Count}");
        Console.ResetColor();
#endif

        Pause();
    }

    private void ShowHistogram()
    {
        DrawHeader();
        var rows = manager.GenerateExpenseHistogram(36);
        if (rows.Count == 0)
        {
            WriteWarning("Расходов пока нет. Добавьте операции, чтобы увидеть график.");
            Pause();
            return;
        }

        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WriteLine("Расходы по категориям");
        Console.ResetColor();

        foreach (var row in rows)
        {
            Console.ForegroundColor = GetCategoryColor(row.Category);
            Console.Write($"{row.Category.ToRussianName(),-18} | ");
            Console.Write(row.Bar);
            Console.ResetColor();
            Console.WriteLine($" {row.Amount:N2}");
        }

        Pause();
    }

    private void ExportReport()
    {
        DrawHeader();
        var from = ReadDate("Дата начала периода (дд.мм.гггг): ");
        var to = ReadDate("Дата окончания периода (дд.мм.гггг): ");
        var defaultPath = Path.Combine(Environment.CurrentDirectory, $"отчет_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
        Console.WriteLine($"Файл по умолчанию: {defaultPath}");
        var path = ReadOptionalString("Введите путь или нажмите Enter: ", defaultPath);

        var exportedPath = manager.ExportReport(from, to, path);
        WriteSuccess($"Отчёт экспортирован: {exportedPath}");
        Pause();
    }

    private static Transaction ReadTransactionData()
    {
        var type = ReadEnum<TransactionType>("Тип операции");
        var category = ReadEnum<TransactionCategory>("Категория");
        var amount = ReadDecimal("Сумма: ");
        var date = ReadDate("Дата (дд.мм.гггг): ");
        var description = ReadRequiredString("Описание: ");

        return new Transaction
        {
            Type = type,
            Category = category,
            Amount = amount,
            Date = date,
            Description = description
        };
    }

    private static void PrintTransactions(IReadOnlyList<Transaction> transactions)
    {
        if (transactions.Count == 0)
        {
            WriteWarning("Операций пока нет.");
            return;
        }

        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("Идентификатор                        | Дата       | Тип    | Категория          | Сумма       | Описание");
        Console.WriteLine(new string('-', 112));
        Console.ResetColor();

        foreach (var transaction in transactions)
        {
            Console.Write($"{transaction.Id} | {transaction.Date:dd.MM.yyyy} | ");
            Console.ForegroundColor = transaction.Type == TransactionType.Доход ? ConsoleColor.Green : ConsoleColor.Red;
            Console.Write($"{transaction.Type.ToRussianName(),-6}");
            Console.ResetColor();
            Console.Write($" | {transaction.Category.ToRussianName(),-18} | ");
            WriteMoney(transaction.Amount, transaction.Type == TransactionType.Доход ? ConsoleColor.Green : ConsoleColor.Red);
            Console.WriteLine($" | {transaction.Description}");
        }
    }

    private static TEnum ReadEnum<TEnum>(string title)
        where TEnum : struct, Enum
    {
        while (true)
        {
            Console.WriteLine(title + ":");
            foreach (var value in Enum.GetValues<TEnum>())
            {
                Console.WriteLine($"{Convert.ToInt32(value)} - {GetEnumDisplayName(value)}");
            }

            var input = ReadRequiredString("Введите номер: ");
            if (int.TryParse(input, out var number) && Enum.IsDefined(typeof(TEnum), number))
            {
                return (TEnum)Enum.ToObject(typeof(TEnum), number);
            }

            WriteWarning("Некорректный выбор.");
        }
    }

    private static decimal ReadDecimal(string prompt)
    {
        while (true)
        {
            var input = ReadRequiredString(prompt);
            if (decimal.TryParse(input, out var value) && value > 0)
            {
                return value;
            }

            WriteWarning("Введите положительное число.");
        }
    }

    private static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            var input = ReadRequiredString(prompt);
            if (DateTime.TryParse(input, out var value))
            {
                return value.Date;
            }

            WriteWarning("Введите дату в формате дд.мм.гггг.");
        }
    }

    private static Guid ReadGuid(string prompt)
    {
        while (true)
        {
            var input = ReadRequiredString(prompt);
            if (Guid.TryParse(input, out var value))
            {
                return value;
            }

            WriteWarning("Введите корректный идентификатор.");
        }
    }

    private static string ReadRequiredString(string prompt)
    {
        while (true)
        {
            Console.Write(prompt);
            var input = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(input))
            {
                return input.Trim();
            }

            WriteWarning("Значение не должно быть пустым.");
        }
    }

    private static string ReadOptionalString(string prompt, string defaultValue)
    {
        Console.Write(prompt);
        var input = Console.ReadLine();
        return string.IsNullOrWhiteSpace(input) ? defaultValue : input.Trim();
    }

    private static string GetEnumDisplayName<TEnum>(TEnum value)
        where TEnum : struct, Enum
    {
        return value switch
        {
            TransactionType type => type.ToRussianName(),
            TransactionCategory category => category.ToRussianName(),
            _ => value.ToString()
        };
    }

    private static void DrawProgressBar(decimal income, decimal expenses)
    {
        var total = income + expenses;
        const int width = 40;
        if (total == 0)
        {
            Console.Write("[");
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write(new string('-', width));
            Console.ResetColor();
            Console.WriteLine("]");
            return;
        }

        var incomePart = total == 0 ? 0 : (int)Math.Round(income / total * width);
        var expensePart = width - incomePart;

        Console.Write("[");
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write(new string('█', incomePart));
        Console.ForegroundColor = ConsoleColor.Red;
        Console.Write(new string('█', expensePart));
        Console.ResetColor();
        Console.WriteLine("]");
    }

    private static void WriteMoney(decimal value, ConsoleColor color)
    {
        Console.ForegroundColor = color;
        Console.Write($"{value:N2}");
        Console.ResetColor();
    }

    private static ConsoleColor GetCategoryColor(TransactionCategory category)
    {
        return category switch
        {
            TransactionCategory.Еда => ConsoleColor.DarkYellow,
            TransactionCategory.Транспорт => ConsoleColor.Blue,
            TransactionCategory.Развлечения => ConsoleColor.Magenta,
            TransactionCategory.Зарплата => ConsoleColor.Green,
            TransactionCategory.Образование => ConsoleColor.Cyan,
            TransactionCategory.Здоровье => ConsoleColor.Red,
            TransactionCategory.КоммунальныеУслуги => ConsoleColor.Yellow,
            _ => ConsoleColor.White
        };
    }

    private static void WriteSuccess(string message)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void WriteWarning(string message)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void WriteError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
    }

    private static void Pause()
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine();
        Console.Write("Нажмите Enter для продолжения...");
        Console.ResetColor();
        Console.ReadLine();
    }
}
