// Файл: FinanceTracker/Program.cs
/*
 История коммитов учебного проекта:
 коммит 1: добавлена модель транзакций и перечисления категорий.
 коммит 2: реализованы интерфейс IDataStorage, JSON-хранилище и MemoryStorage для подмены модуля.
 коммит 3: добавлена бизнес-логика FinanceManager, ASCII-гистограмма и экспорт отчётов.
 коммит 4: подключён ConsoleUI, обработка исключений и журналирование в error.log.

 Интеграция модулей:
 Program.cs создаёт зависимости вручную: IDataStorage -> FinanceManager -> ConsoleUI.
 Это упрощённая имитация Dependency Injection: бизнес-логика зависит от интерфейса,
 поэтому JsonFileStorage можно заменить на MemoryStorage без изменения FinanceManager.
*/

using FinanceTracker.Core.Exceptions;
using FinanceTracker.Core.Interfaces;
using FinanceTracker.Core.Services;
using FinanceTracker.UI;

namespace FinanceTracker;

/// <summary>
/// Точка входа в консольное приложение.
/// </summary>
public static class Program
{
    private const string LogFileName = "error.log";

    /// <summary>
    /// Запускает приложение, связывает модули и выполняет глобальную обработку исключений.
    /// </summary>
    /// <param name="args">Аргументы командной строки. Используйте --memory или --память для хранилища в памяти.</param>
    /// <returns>Код завершения приложения.</returns>
    public static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

#if DEBUG
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine("[ОТЛАДКА] Приложение запущено в режиме отладки.");
            Console.ResetColor();
#endif

            IDataStorage storage = CreateStorage(args);
            var manager = new FinanceManager(storage);
            var ui = new ConsoleUI(manager);

            ui.ShowLoadingAnimation("Загрузка финансового пространства");
            ui.Run();
            return 0;
        }
        catch (FinanceTrackerException ex)
        {
            LogError(ex);
            WriteFatalError($"Ошибка приложения: {ex.Message}");
            return 1;
        }
        catch (IOException ex)
        {
            LogError(ex);
            WriteFatalError($"Ошибка работы с файлом: {ex.Message}");
            return 2;
        }
        catch (UnauthorizedAccessException ex)
        {
            LogError(ex);
            WriteFatalError($"Нет доступа к файлу или папке: {ex.Message}");
            return 3;
        }
        catch (Exception ex)
        {
            LogError(ex);
            WriteFatalError($"Непредвиденная ошибка: {ex.Message}");
            return 99;
        }
    }

    /// <summary>
    /// Создаёт модуль хранения данных по аргументам запуска.
    /// </summary>
    /// <param name="args">Аргументы командной строки.</param>
    /// <returns>Экземпляр хранилища данных.</returns>
    public static IDataStorage CreateStorage(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);

        var useMemoryStorage = args.Any(arg =>
                arg.Equals("--memory", StringComparison.OrdinalIgnoreCase)
                || arg.Equals("--память", StringComparison.OrdinalIgnoreCase))
            || string.Equals(Environment.GetEnvironmentVariable("FINANCE_TRACKER_STORAGE"), "memory", StringComparison.OrdinalIgnoreCase)
            || string.Equals(Environment.GetEnvironmentVariable("FINANCE_TRACKER_STORAGE"), "память", StringComparison.OrdinalIgnoreCase);

        if (useMemoryStorage)
        {
            return new MemoryStorage();
        }

        var dataPath = Path.Combine(Environment.CurrentDirectory, "операции.json");
        return new JsonFileStorage(dataPath);
    }

    /// <summary>
    /// Записывает ошибку в файл журнала.
    /// </summary>
    /// <param name="exception">Исключение для записи.</param>
    public static void LogError(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        var logPath = Path.Combine(Environment.CurrentDirectory, LogFileName);
        var text = $"""
            [{DateTime.Now:yyyy-MM-dd HH:mm:ss}]
            {exception.GetType().Name}: {exception.Message}
            {exception.StackTrace}

            """;

        File.AppendAllText(logPath, text);
    }

    private static void WriteFatalError(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();
        Console.WriteLine($"Подробности записаны в {LogFileName}");
    }
}
